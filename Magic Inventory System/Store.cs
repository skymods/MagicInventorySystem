namespace MagicInventorySystem
{
    class Store
    {
        public int StoreID { get; set; }
        public string StoreName { get; set; }

        public Store()
        {

        }

        public Store(int StoreID, string StoreName)
        {
            this.StoreID = StoreID;
            this.StoreName = StoreName;
        }
    }
}
