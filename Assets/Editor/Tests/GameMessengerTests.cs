using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.Messaging;
using HaremSeeker.Core.State;
using NUnit.Framework;
using UnityEngine;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class GameMessengerTests
    {
        private readonly struct SampleMessage : IMessage
        {
            public readonly int Value;

            public SampleMessage(int value)
            {
                Value = value;
            }
        }

        private sealed class StateOwner
        {
            public int Sum;
        }

        [SetUp]
        public void SetUp()
        {
            GameMessenger.ResetForTest();
        }

        [TearDown]
        public void TearDown()
        {
            GameMessenger.ResetForTest();
        }

        [Test]
        public void GlobalPublish_DeliversInOrder_AndRespectsDispose()
        {
            var calls = new List<string>();
            var sub2 = GameMessenger.Global.Subscribe<SampleMessage>(m => calls.Add($"order10:{m.Value}"), order: 10);
            var sub1 = GameMessenger.Global.Subscribe<SampleMessage>(m => calls.Add($"order0:{m.Value}"), order: 0);

            GameMessenger.Global.Publish(new SampleMessage(42));
            CollectionAssert.AreEqual(new[] { "order0:42", "order10:42" }, calls);

            sub1.Dispose();
            Assert.IsFalse(sub1.IsActive);
            calls.Clear();

            GameMessenger.Global.Publish(new SampleMessage(7));
            CollectionAssert.AreEqual(new[] { "order10:7" }, calls);
            sub2.Dispose();
        }

        [Test]
        public void CachedPublisher_PublishesDirectlyToSameBroker()
        {
            int total = 0;
            using var sub = GameMessenger.Global.Subscribe<SampleMessage>(m => total += m.Value);
            var publisher = GameMessenger.Global.Cache<SampleMessage>();

            publisher.Publish(new SampleMessage(5));
            publisher.Publish(new SampleMessage(8));
            Assert.AreEqual(13, total);
        }

        [Test]
        public void ScopedAndUnityScope_IsolateChannelsCleanly()
        {
            int globalHits = 0;
            int scopeAHits = 0;
            int unityHits = 0;
            var go = new GameObject("ScopedOwner");
            try
            {
                using var sGlobal = GameMessenger.Global.Subscribe<SampleMessage>(_ => globalHits++);
                using var sA = GameMessenger.Scope("channel-a").Subscribe<SampleMessage>(_ => scopeAHits++);
                using var sUnity = GameMessenger.UnityScope(go).Subscribe<SampleMessage>(_ => unityHits++);

                GameMessenger.Scope("channel-a").Publish(new SampleMessage(1));
                Assert.AreEqual(0, globalHits);
                Assert.AreEqual(1, scopeAHits);
                Assert.AreEqual(0, unityHits);

                GameMessenger.UnityScope(go).Publish(new SampleMessage(2));
                Assert.AreEqual(0, globalHits);
                Assert.AreEqual(1, scopeAHits);
                Assert.AreEqual(1, unityHits);

                GameMessenger.ClearScope(go);
                GameMessenger.UnityScope(go).Publish(new SampleMessage(3));
                Assert.AreEqual(1, unityHits, "Cleared UnityScope must stop receiving messages.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void WithState_StaticHandler_DeliversWithoutClosure()
        {
            var owner = new StateOwner();
            using var sub = GameMessenger.Global.Subscribe<SampleMessage, StateOwner>(
                owner,
                static (state, msg) => state.Sum += msg.Value);

            GameMessenger.Global.Publish(new SampleMessage(10));
            GameMessenger.Global.Publish(new SampleMessage(25));
            Assert.AreEqual(35, owner.Sum);
        }

        [Test]
        public void ReEntrantSubscribeAndUnsubscribe_DuringPublish_DoesNotThrow()
        {
            var log = new List<string>();
            ISubscription self = null;
            ISubscription added = null;

            self = GameMessenger.Global.Subscribe<SampleMessage>(m =>
            {
                log.Add("first");
                self?.Dispose();
                added = GameMessenger.Global.Subscribe<SampleMessage>(_ => log.Add("added"));
            });

            GameMessenger.Global.Publish(new SampleMessage(1));
            CollectionAssert.AreEqual(new[] { "first" }, log);

            log.Clear();
            GameMessenger.Global.Publish(new SampleMessage(2));
            CollectionAssert.AreEqual(new[] { "added" }, log);
            added?.Dispose();
        }

        [Test]
        public void CancellationToken_AutoUnsubscribes()
        {
            int count = 0;
            using var cts = new CancellationTokenSource();
            var sub = GameMessenger.Global.Subscribe<SampleMessage>(_ => count++, ct: cts.Token);

            GameMessenger.Global.Publish(new SampleMessage(1));
            Assert.AreEqual(1, count);

            cts.Cancel();
            Assert.IsFalse(sub.IsActive);

            GameMessenger.Global.Publish(new SampleMessage(2));
            Assert.AreEqual(1, count);
        }

        [Test]
        public void PublishAsync_AwaitsHandlersInOrder()
        {
            var order = new List<int>();
            using var s1 = GameMessenger.Global.SubscribeAsync<SampleMessage>(async m =>
            {
                await UniTask.CompletedTask;
                order.Add(m.Value + 1);
            }, order: 1);
            using var s2 = GameMessenger.Global.SubscribeAsync<SampleMessage>(async m =>
            {
                await UniTask.CompletedTask;
                order.Add(m.Value + 2);
            }, order: 2);

            GameMessenger.Global.PublishAsync(new SampleMessage(10)).GetAwaiter().GetResult();
            CollectionAssert.AreEqual(new[] { 11, 12 }, order);
        }

        [Test]
        public void GameStateManager_ForwardsDomainChangedToGameMessenger()
        {
            var received = new List<DomainChangedMessage>();
            using var sub = GameMessenger.Global.Subscribe<DomainChangedMessage>(m => received.Add(m));

            var manager = new GameStateManager();
            manager.NotifyDomainChanged("base", "CollectResources");

            Assert.AreEqual(1, received.Count);
            Assert.AreEqual("base", received[0].Domain);
            Assert.AreEqual("CollectResources", received[0].Reason);
        }

        [Test]
        public void TutorialSignalMessage_And_HeroLevelChangedMessage_DeliverExpectedPayloads()
        {
            var tutorials = new List<TutorialSignalMessage>();
            var levels = new List<HeroLevelChangedMessage>();
            using var subTutorial = GameMessenger.Global.Subscribe<TutorialSignalMessage>(m => tutorials.Add(m));
            using var subLevel = GameMessenger.Global.Subscribe<HeroLevelChangedMessage>(m => levels.Add(m));

            var payload = new dnntung.Tutorial.TutorialSignalData
            {
                Signal = dnntung.Tutorial.TutorialSignal.TaskCompleted,
                Data = new dnntung.Tutorial.TutorialSignalPayload
                {
                    MissionId = "NV1",
                    TaskIndex = 0,
                    AchievementId = "ach-1"
                }
            };

            GameMessenger.Global.Publish(new TutorialSignalMessage(payload));
            GameMessenger.Global.Publish(new TutorialSignalMessage(null));
            GameMessenger.Global.Publish(new HeroLevelChangedMessage(12));

            Assert.AreEqual(2, tutorials.Count);
            Assert.AreSame(payload, tutorials[0].SignalData);
            Assert.AreEqual(dnntung.Tutorial.TutorialSignal.TaskCompleted, tutorials[0].SignalData.Signal);
            Assert.IsNull(tutorials[1].SignalData);

            Assert.AreEqual(1, levels.Count);
            Assert.AreEqual(12, levels[0].NewLevel);
        }

        [Test]
        public void RepeatedSubscribePublishDisposeCycles_LeaveZeroActiveSubscribersAndDoNotFireAfterDispose()
        {
            var owner = new StateOwner();
            var categories = new[] { ResourceCategories.Resource, ResourceCategories.Quest };

            for (var cycle = 0; cycle < 5; cycle++)
            {
                var sub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, StateOwner>(
                    owner,
                    static (state, msg) => state.Sum += msg.Categories.Count);

                GameMessenger.Global.Publish(new ResourcesRefreshedMessage(categories));
                Assert.AreEqual((cycle + 1) * 2, owner.Sum);
                Assert.IsTrue(sub.IsActive);

                sub.Dispose();
                Assert.IsFalse(sub.IsActive);
                Assert.AreEqual(0, GetGlobalSubscriberCount<ResourcesRefreshedMessage>(),
                    $"Expected 0 active subscribers after dispose on cycle {cycle}.");

                GameMessenger.Global.Publish(new ResourcesRefreshedMessage(categories));
                Assert.AreEqual((cycle + 1) * 2, owner.Sum,
                    $"Disposed subscriber must not fire on cycle {cycle}.");
            }
        }

        [Test]
        public void DestroyedUnityTarget_AutoPrunesOnPublish_AndClearedScopeStopsDelivering()
        {
            var go = new GameObject("TempSubscriber");
            var hits = 0;
            var sub = GameMessenger.Global.Subscribe<SampleMessage, GameObject>(
                go,
                (_, _) => hits++);

            var scopedGo = new GameObject("TempScopedChannel");
            var scopedHits = 0;
            var scopedSub = GameMessenger.UnityScope(scopedGo).Subscribe<SampleMessage>(_ => scopedHits++);

            Object.DestroyImmediate(go);
            GameMessenger.Global.Publish(new SampleMessage(1));

            Assert.AreEqual(0, hits, "Destroyed UnityEngine.Object target must not receive messages.");
            Assert.IsFalse(sub.IsActive, "Destroyed UnityEngine.Object subscription must auto-deactivate.");
            Assert.AreEqual(0, GetGlobalSubscriberCount<SampleMessage>());

            GameMessenger.ClearScope(scopedGo);
            Assert.IsFalse(scopedSub.IsActive);
            GameMessenger.UnityScope(scopedGo).Publish(new SampleMessage(2));
            Assert.AreEqual(0, scopedHits);
            Object.DestroyImmediate(scopedGo);
        }

        private static int GetGlobalSubscriberCount<TMessage>() where TMessage : IMessage
        {
            var global = GameMessenger.Global;
            var brokersField = typeof(Messenger).GetField("_brokers", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(brokersField);
            var brokers = (IDictionary)brokersField.GetValue(global);
            if (!brokers.Contains(typeof(TMessage))) return 0;

            var broker = brokers[typeof(TMessage)];
            var entriesField = broker.GetType().GetField("_entries", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(entriesField);
            var entries = (ICollection)entriesField.GetValue(broker);
            return entries.Count;
        }
    }
}
