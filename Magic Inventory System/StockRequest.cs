namespace MagicInventorySystem
{
    class StockRequest
    {
        public int RequestID { get; set; }
        public string StoreName { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public int Stock { get; set; }
        public bool Availability { get; set; }

        public StockRequest()
        {

        }

        public StockRequest(int RequestID, string StoreName, string ProductName, int Quantity, int Stock, bool Availability)
        {
            this.RequestID = RequestID;
            this.StoreName = StoreName;
            this.ProductName = ProductName;
            this.Quantity = Quantity;
            this.Stock = Stock;
            this.Availability = Availability;
        }
    }
}
