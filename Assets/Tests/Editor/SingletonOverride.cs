using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Zillneuron.Utilities;

/// <summary>Swaps a MonoSingleton's static instance (and clears its shutdown flag) and restores both on Dispose.</summary>
internal sealed class SingletonOverride<T> : IDisposable where T : MonoBehaviour
{
    private static readonly FieldInfo InstanceField = typeof(MonoSingleton<T>).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
    private static readonly FieldInfo ShuttingDownField = typeof(MonoSingleton<T>).GetField("shuttingDown", BindingFlags.Static | BindingFlags.NonPublic);

    private readonly object previousInstance;
    private readonly object previousShuttingDown;

    public SingletonOverride(T replacement)
    {
        Assert.IsNotNull(InstanceField, "MonoSingleton<T>.instance field not found");
        Assert.IsNotNull(ShuttingDownField, "MonoSingleton<T>.shuttingDown field not found");
        previousInstance = InstanceField.GetValue(null);
        previousShuttingDown = ShuttingDownField.GetValue(null);
        InstanceField.SetValue(null, replacement);
        ShuttingDownField.SetValue(null, false);
    }

    public void Dispose()
    {
        InstanceField.SetValue(null, previousInstance);
        ShuttingDownField.SetValue(null, previousShuttingDown);
    }
}
