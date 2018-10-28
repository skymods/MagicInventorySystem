namespace MagicInventorySystem
{
    class Inventory
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public int Stock { get; set; }

        public Inventory()
        {

        }

        public Inventory(int ProductID, string ProductName, int Stock)
        {
            this.ProductID = ProductID;
            this.ProductName = ProductName;
            this.Stock = Stock;
        }
    }
}
