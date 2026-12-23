using System;
using UnityEngine;

namespace HaremSeeker.Core.Messaging
{
    public readonly struct UnityObjectRef : IEquatable<UnityObjectRef>
    {
        public int InstanceId { get; }

        public UnityObjectRef(int instanceId)
        {
            InstanceId = instanceId;
        }

        public static UnityObjectRef From(UnityEngine.Object obj)
        {
            return new UnityObjectRef(obj != null ? obj.GetInstanceID() : 0);
        }

        public bool Equals(UnityObjectRef other)
        {
            return InstanceId == other.InstanceId;
        }

        public override bool Equals(object obj)
        {
            return obj is UnityObjectRef other && Equals(other);
        }

        public override int GetHashCode()
        {
            return InstanceId;
        }

        public static bool operator ==(UnityObjectRef left, UnityObjectRef right)
        {
            return left.InstanceId == right.InstanceId;
        }

        public static bool operator !=(UnityObjectRef left, UnityObjectRef right)
        {
            return left.InstanceId != right.InstanceId;
        }

        public override string ToString()
        {
            return $"UnityObjectRef({InstanceId})";
        }
    }
}
