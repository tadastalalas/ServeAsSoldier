using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;

namespace ServeAsSoldier.UI;

public class ItemImageIdentifierVM : ImageIdentifierVM
{
    public ItemImageIdentifierVM(ItemObject item) => ImageIdentifier = new ItemImageIdentifier(item);
}