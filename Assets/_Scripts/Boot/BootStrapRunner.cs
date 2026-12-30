using System;
using System.Collections.Generic;
using Game.SaveSystem;
using UnityEngine;
using Zenject;

/// <summary>
/// Starts every <see cref="IBootStrapService"/> of the project context once, in the order <c>BootInstaller</c> gives
/// them with <see cref="BootStrapOrderExtensions.BindBootStrapOrder{T}"/>: <see cref="GameBoot"/> calls <see cref="Run"/>
/// once the saves can be read, before anything else of the game reads a save.
/// </summary>
/// <remarks>
/// A scene started in the editor without Boot has no GameBoot to call it, and its objects read saves in their Awake:
/// there the services start the moment the project context is built (<see cref="ProjectContext.PostResolve"/>, still
/// within the scene context's Awake, before the scene's own objects wake).
/// A service without an order starts after the ordered ones, in the order Zenject hands them over.
/// </remarks>
public sealed class BootStrapRunner : IDisposable
{
    private const int UnorderedOrder = int.MaxValue;

    private readonly List<IBootStrapService> _services;
    private readonly List<BootStrapOrder> _orders;

    public BootStrapRunner(
        [InjectOptional] List<IBootStrapService> services,
        [InjectOptional] List<BootStrapOrder> orders)
    {
        _services = services ?? new List<IBootStrapService>();
        _orders = orders ?? new List<BootStrapOrder>();

        // Built while the project context resolves: it says when it is done right after.
        ProjectContext.PostResolve += OnProjectContextResolved;
    }

    /// <summary>The boot services have been started.</summary>
    public bool IsDone { get; private set; }

    /// <summary>Starts the boot services, each once; a second call does nothing.</summary>
    public void Run()
    {
        if (IsDone)
            return;

        IsDone = true;
        foreach (IBootStrapService service in Ordered())
            service.BootInitialize();
    }

    public void Dispose()
    {
        ProjectContext.PostResolve -= OnProjectContextResolved;
    }

    private void OnProjectContextResolved()
    {
        ProjectContext.PostResolve -= OnProjectContextResolved;

        // The scene that built the context is loaded by now: no GameBoot in it, no one else to start the services.
        if (UnityEngine.Object.FindAnyObjectByType<GameBoot>() == null)
            Run();
    }

    private List<IBootStrapService> Ordered()
    {
        var ordered = new List<(IBootStrapService Service, int Order, int Index)>(_services.Count);
        for (int i = 0; i < _services.Count; i++)
            ordered.Add((_services[i], OrderOf(_services[i]), i));

        // Stable: services of the same order keep the order Zenject handed them over in.
        ordered.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : a.Index.CompareTo(b.Index));

        var result = new List<IBootStrapService>(ordered.Count);
        foreach (var entry in ordered)
            result.Add(entry.Service);
        return result;
    }

    private int OrderOf(IBootStrapService service)
    {
        foreach (BootStrapOrder order in _orders)
        {
            if (order.Type.IsInstanceOfType(service))
                return order.Order;
        }

        return UnorderedOrder;
    }
}

/// <summary>When the boot services of a type start: lower first. The type may be an interface the service implements.</summary>
public sealed class BootStrapOrder
{
    public BootStrapOrder(Type type, int order)
    {
        Type = type ?? throw new ArgumentNullException(nameof(type));
        Order = order;
    }

    public Type Type { get; }

    public int Order { get; }
}

public static class BootStrapOrderExtensions
{
    /// <summary>
    /// Starts the boot services that are a <typeparamref name="T"/> at <paramref name="order"/> (lower first), like
    /// Zenject's <c>BindInitializableExecutionOrder</c> does for initializables.
    /// </summary>
    public static void BindBootStrapOrder<T>(this DiContainer container, int order)
    {
        container.BindInstance(new BootStrapOrder(typeof(T), order)).WhenInjectedInto<BootStrapRunner>();
    }
}
