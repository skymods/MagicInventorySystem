using System;
using System.Collections.Generic;

namespace MagicInventorySystem
{
    class InventoryComparer : IEqualityComparer<Inventory>
    {
        public bool Equals(Inventory x, Inventory y)
        {
            if (Object.ReferenceEquals(x, y)) return true;
            if (Object.ReferenceEquals(x, null) || Object.ReferenceEquals(y, null))
                return false;
            return x.ProductID == y.ProductID && x.ProductName == y.ProductName;
        }

        public int GetHashCode(Inventory inventory)
        {
            if (Object.ReferenceEquals(inventory, null)) return 0;
            int hashProductID = inventory.ProductID.GetHashCode();
            int hashProductName = inventory.ProductName.GetHashCode();
            return hashProductID ^ hashProductName;
        }
    }
}
// Reference: https://msdn.microsoft.com/en-us/library/bb336390(v=vs.110).aspx
