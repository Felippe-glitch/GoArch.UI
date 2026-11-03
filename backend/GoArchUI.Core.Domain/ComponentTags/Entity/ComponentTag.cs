using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Domain.ComponentTags.Entity;

public class ComponentTag
{
    public virtual Guid ComponentId { get; protected set; }
    public virtual Guid TagId { get; protected set; }

    protected ComponentTag() { }

    internal ComponentTag(Guid componentId, Guid tagId)
    {
        ComponentId = componentId;
        TagId = tagId;
    }
}
