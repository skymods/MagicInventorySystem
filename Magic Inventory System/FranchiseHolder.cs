using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace MagicInventorySystem
{
    class FranchiseHolder
    {
        List<Store> Stores = new List<Store>();
        List<Inventory> StoreInventory = new List<Inventory>();
        List<Inventory> InsufficientInventory = new List<Inventory>();
        List<Inventory> ExceptInventory = new List<Inventory>();
        
        public Store GetStore(int StoreID) => Stores.FirstOrDefault(x => x.StoreID == StoreID);
        public Inventory GetItem(int ProductID) => InsufficientInventory.FirstOrDefault(x => x.ProductID == ProductID);
        public Inventory GetInventory(int ProductID) => ExceptInventory.FirstOrDefault(x => x.ProductID == ProductID);

        public void Run()
        {
            Console.WriteLine("\nStores\n");
            DisplayStore();
            while (true)
            {
                Console.Write("\nEnter the store to use: ");
                var input = Console.ReadLine();
                if (string.IsNullOrEmpty(input))
                {
                    Stores.Clear();
                    Console.WriteLine("\nNo input.");
                    break;
                }
                if (!int.TryParse(input, out var id))
                {
                    Console.WriteLine("\nInvalid input.");
                    continue;
                }
                Store store = GetStore(id);
                if (store == null)
                {
                    Console.WriteLine("\nNo such store.");
                    continue;
                }
                DisplayOption(store);
                Stores.Clear();
                break;
            }
        }
        
        private void DisplayStore()
        {
            SqlConnection connection = null;
            SqlCommand query = null;
            SqlDataReader read = null;
            try
            {
                connection = Driver.SQLConnection;
                query = new SqlCommand("SELECT StoreID, Name From dbo.Store;", connection);
                connection.Open();
                read = query.ExecuteReader();
                var StoreID = read.GetOrdinal("StoreID");
                var StoreName = read.GetOrdinal("Name");
                while (read.Read())
                {
                    var Store = new Store
                    {
                        StoreID = read.GetInt32(StoreID),
                        StoreName = read.GetString(StoreName)
                    };
                    Stores.Add(Store);
                }
                Console.WriteLine("{0,-10}{1,-20}", "ID", "Name");
                foreach (var x in Stores)
                {
                    Console.WriteLine("{0,-10}{1,-20}",
                                        x.StoreID,
                                        x.StoreName);
                }
            }
            catch (SqlException se)
            {
                Console.WriteLine(se);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
            finally
            {
                read.Close();
                query.Dispose();
                connection.Close();
            }
        }

        private void DisplayFranchiseHolderMenu(Store store)
        {
            Console.WriteLine();
            Console.WriteLine("Welcome to Marvelous Magic (Franchise Holder - {0})", store.StoreName);
            Console.WriteLine("==========================");
            Console.WriteLine("1. Display Inventory");
            Console.WriteLine("2. Stock Request (Threshold)");
            Console.WriteLine("3. Add New Inventory Item");
            Console.WriteLine("4. Return to Main Menu");
            Console.WriteLine();
        }

        private void DisplayOption(Store store)
        {
            String menuInput;
            int menuSelection = 0;

            do
            {
                DisplayFranchiseHolderMenu(store);
                Console.Write("Enter an option: ");
                menuInput = Console.ReadLine();

                if (menuInput.Length != 1)
                {
                    Console.WriteLine("\nInvalid input. Please try again.");
                    continue;
                }

                menuSelection = menuInput[0];

                switch (menuSelection)
                {
                    case '1':
                        DisplayInventory(store);
                        break;
                    case '2':
                        StockRequest(store);
                        break;
                    case '3':
                        AddNewInventoryItem(store);
                        break;
                    case '4':
                        ReturnToMainMenu();
                        break;
                    default:
                        Console.WriteLine("\nInvalid input. Please try again.");
                        break;
                }
            } while (menuSelection != '4');
        }

        private void DisplayInventory(Store store)
        {
            String s = "No inventory in store.";
            GetStoreInventory(store, StoreInventory);
            PrintInventory(StoreInventory, s);
            StoreInventory.Clear();
        }
        
        public void GetStoreInventory(Store store, List<Inventory> inventories)
        {
            SqlConnection connection = null;
            SqlCommand query = null;
            SqlDataReader read = null;
            try
            {
                connection = Driver.SQLConnection;
                query = new SqlCommand("SELECT si.ProductID, p.Name, si.StockLevel From dbo.StoreInventory si JOIN dbo.Product p ON si.ProductID = p.ProductID WHERE si.StoreID = @StoreID;", connection);
                query.Parameters.AddWithValue("StoreID", store.StoreID);
                connection.Open();
                read = query.ExecuteReader();
                var ProductID = read.GetOrdinal("ProductID");
                var ProductName = read.GetOrdinal("Name");
                var Stock = read.GetOrdinal("StockLevel");
                while (read.Read())
                {
                    var Inventory = new Inventory
                    {
                        ProductID = read.GetInt32(ProductID),
                        ProductName = read.GetString(ProductName),
                        Stock = read.GetInt32(Stock)
                    };
                    inventories.Add(Inventory);
                }
            }
            catch (SqlException se)
            {
                Console.WriteLine(se);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
            finally
            {
                read.Close();
                query.Dispose();
                connection.Close();
            }
        }

        private void PrintInventory(List<Inventory> inventories, String s)
        {
            Console.WriteLine("\nInventory\n");
            if (!inventories.Any())
            {
                Console.WriteLine(s);
            }
            else
            {
                Console.WriteLine("{0,-5} {1,-25} {2,-35}", "ID", "Product", "Current Stock");
                foreach (var x in inventories)
                {
                    Console.WriteLine("{0,-5} {1,-25} {2,-35}",
                                        x.ProductID,
                                        x.ProductName,
                                        x.Stock);
                }
            }
        }
        
        private void StockRequest(Store store)
        {
            GetStoreInventory(store, StoreInventory);
            if (StoreInventory.Any())
            {
                while (true)
                {
                    Console.Write("\nEnter threshold for re-stocking: ");
                    var input = Console.ReadLine();
                    if (string.IsNullOrEmpty(input))
                    {
                        StoreInventory.Clear();
                        Console.WriteLine("\nNo input.");
                        break;
                    }
                    if (!int.TryParse(input, out var threshold))
                    {
                        Console.WriteLine("\nInvalid input.");
                        continue;
                    }
                    DetermineThreshold(store, threshold);
                    StoreInventory.Clear();
                    break;
                }
            }
            else
            {
                StoreInventory.Clear();
                Console.WriteLine("\nNo inventory in store.");
            }
        }

        private void DetermineThreshold(Store store, int threshold)
        {
            foreach (var x in StoreInventory)
            {
                if (x.Stock < threshold)
                {
                    InsufficientInventory.Add(x);
                }
            }
            if (!InsufficientInventory.Any())
            {
                Console.WriteLine("\nAll inventory stock levels are equal to or above {0}.", threshold);
                return;
            }
            Console.WriteLine("\nInventory\n");
            Console.WriteLine("{0,-5} {1,-25} {2,-35}", "ID", "Product", "Current Stock");
            foreach (var x in InsufficientInventory)
            {
                Console.WriteLine("{0,-5} {1,-25} {2,-35}",
                                    x.ProductID,
                                    x.ProductName,
                                    x.Stock);
            }
            GenerateRequest(store, threshold);
        }

        private void GenerateRequest(Store store, int threshold)
        {
            while (true)
            {
                Console.Write("\nEnter request to process: ");
                var input = Console.ReadLine();
                Console.WriteLine();
                if (string.IsNullOrEmpty(input))
                {
                    InsufficientInventory.Clear();
                    Console.WriteLine("No input.");
                    break;
                }
                if (!int.TryParse(input, out var id))
                {
                    Console.WriteLine("Invalid input.");
                    continue;
                }
                Inventory item = GetItem(id);
                if (item == null)
                {
                    Console.WriteLine("No such item.");
                    continue;
                }
                GenerateStockRequest(store, item, threshold);
                Console.WriteLine("Stock request created.");
                InsufficientInventory.Clear();
                break;
            }
        }

        private void GenerateStockRequest(Store store, Inventory item, int quantity)
        {
            SqlConnection connection = null;
            SqlCommand command = null;
            try
            {
                connection = Driver.SQLConnection;
                connection.Open();
                command = connection.CreateCommand();
                command.CommandText = "INSERT INTO dbo.StockRequest (StoreID, ProductID, Quantity) VALUES (@StoreID, @ProductID ,@Quantity);";
                command.Parameters.AddWithValue("StoreID", store.StoreID);
                command.Parameters.AddWithValue("ProductID", item.ProductID);
                command.Parameters.AddWithValue("Quantity", quantity);
                command.ExecuteNonQuery();
            }
            catch (SqlException se)
            {
                Console.WriteLine(se);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
            finally
            {
                command.Dispose();
                connection.Close();
            }
        }

        private void AddNewInventoryItem(Store store)
        {
            List<Inventory> OwnerInventory = new List<Inventory>();
            Owner owner = new Owner();
            owner.GetOwnerInventory(OwnerInventory);
            GetStoreInventory(store, StoreInventory);
            ExceptInventory = OwnerInventory.Except(StoreInventory, new InventoryComparer()).ToList();
            String s = "No new products available.";
            PrintInventory(ExceptInventory, s);
            if (ExceptInventory.Any())
            {
                while (true)
                {
                    Console.Write("\nEnter product to add: ");
                    var input = Console.ReadLine();
                    Console.WriteLine();
                    if (string.IsNullOrEmpty(input))
                    {
                        ExceptInventory.Clear();
                        Console.WriteLine("No input.");
                        break;
                    }
                    if (!int.TryParse(input, out var id))
                    {
                        Console.WriteLine("Invalid input.");
                        continue;
                    }
                    Inventory item = GetInventory(id);
                    if (item == null)
                    {
                        Console.WriteLine("No such item.");
                        continue;
                    }
                    var quantity = 1;
                    GenerateStockRequest(store, item, quantity);
                    Console.WriteLine("Stock request created.");
                    ExceptInventory.Clear();
                    break;
                }
            }
            StoreInventory.Clear();
        }

        private void ReturnToMainMenu()
        {

        }
    }
}
