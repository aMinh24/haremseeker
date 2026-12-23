using System.Collections.Generic;
using System.Linq;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;


public class AddressableGetData
{
        public AsyncOperationHandle handler;
        public bool isPersistent = false;
}

public class AddressableGetter
{
        private Dictionary<string, AddressableGetData> _assets =
                new Dictionary<string, AddressableGetData>();

        public int ActiveHandleCount => _assets.Count;

        public object Get(string address)
        {
                var data = _assets.GetValueOrDefault(address);
                if (data?.handler.IsValid() ?? false)
                {
                        return data!.handler.Result;
                }
                return null;
        }

        public void Set(string address, AsyncOperationHandle handler, bool shouldPersistent = false)
        {
                Common.print($"Addressable set {address} {handler} {shouldPersistent}");
                if (_assets.TryGetValue(address, out var existing))
                {
                        if (existing != null && existing.handler.Equals(handler))
                        {
                                existing.isPersistent |= shouldPersistent;
                                return;
                        }

                        Common.print($"Addressable duplicated {address} replacing old handle {existing?.handler} with {handler} {shouldPersistent}");
                        if (existing != null && existing.handler.IsValid())
                        {
                                Addressables.Release(existing.handler);
                        }
                        _assets.Remove(address);
                }
                _assets[address] = new AddressableGetData() { handler = handler, isPersistent = shouldPersistent };
        }
        
        public void Release(AsyncOperationHandle handler)
        {
                Logger.Info("Releasing " + handler);
                foreach (var key in _assets.Keys.ToList())
                {
                        if (_assets[key].handler.Equals(handler))
                        {
                                if (_assets[key].handler.IsValid())
                                {
                                        Addressables.Release(_assets[key].handler);
                                }
                                _assets.Remove(key);
                                Logger.Info(key, "released");
                        }
                }
        }
        
        public void Release(string address)
        {
                Logger.Info("Releasing " + address);
                if (_assets.ContainsKey(address))
                {
                        if (_assets[address].handler.IsValid())
                        {
                                Addressables.Release(_assets[address].handler);
                        }
                        _assets.Remove(address);
                        Logger.Info(address, "released");
                }
        }

        public void CleanUp(bool forceClearPersistent = false)
        {
                Logger.Info("Releasing");
                foreach (var key in _assets.Keys.ToList())
                {
                        if (!forceClearPersistent && _assets[key].isPersistent) continue;
                        Release(key);
                }
                
                Logger.ValidInfo("All permanent assets released");
        }
        
}



