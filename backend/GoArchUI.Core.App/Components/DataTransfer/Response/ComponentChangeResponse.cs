namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>A part of a component (variant, file, preview) just created or changed, with the component's new state.</summary>
public record ComponentChangeResponse<T>
{
    public ComponentStateResponse Component { get; init; }
    public T Item { get; init; }
}
