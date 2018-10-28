using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace MagicInventorySystem
{
    class Owner
    {
        List<StockRequest> StockRequests = new List<StockRequest>();
        List<Inventory> OwnerInventory = new List<Inventory>();

        public StockRequest GetRequest(int RequestID) => StockRequests.FirstOrDefault(x => x.RequestID == RequestID);
        public Inventory GetItem(int ProductID) => OwnerInventory.FirstOrDefault(x => x.ProductID == ProductID);
        
        public void Run()
        {
            String menuInput;
            int menuSelection = 0;

            do
            {
                DisplayOwnerMenu();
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
                        DisplayAllStockRequests();
                        break;
                    case '2':
                        DisplayOwnerInventory();
                        break;
                    case '3':
                        ResetStock();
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

        private void DisplayOwnerMenu()
        {
            Console.WriteLine();
            Console.WriteLine("Welcome to Marvelous Magic (Owner)");
            Console.WriteLine("==========================");
            Console.WriteLine("1. Display All Stock Requests");
            Console.WriteLine("2. Display Owner Inventory");
            Console.WriteLine("3. Reset Inventory Item Stock");
            Console.WriteLine("4. Return to Main Menu");
            Console.WriteLine();
        }

        private void DisplayAllStockRequests()
        {
            SqlConnection connection = null;
            SqlCommand query = null;
            SqlDataReader read = null;
            try
            {
                connection = Driver.SQLConnection;
                query = new SqlCommand("SELECT sr.stockRequestID, s.Name AS 'StoreName', p.Name AS 'ProductName', sr.Quantity, oi.StockLevel FROM (((dbo.StockRequest sr JOIN dbo.Store s ON sr.StoreID = s.StoreID) JOIN dbo.Product p ON sr.ProductID = p.ProductID) JOIN dbo.OwnerInventory oi ON sr.ProductID = oi.ProductID);", connection);
                connection.Open();
                read = query.ExecuteReader();
                var RequestID = read.GetOrdinal("stockRequestID");
                var StoreName = read.GetOrdinal("StoreName");
                var ProductName = read.GetOrdinal("ProductName");
                var Quantity = read.GetOrdinal("Quantity");
                var Stock = read.GetOrdinal("StockLevel");
                while (read.Read())
                {
                    var StockRequest = new StockRequest
                    {
                        RequestID = read.GetInt32(RequestID),
                        StoreName = read.GetString(StoreName),
                        ProductName = read.GetString(ProductName),
                        Quantity = read.GetInt32(Quantity),
                        Stock = read.GetInt32(Stock),
                        Availability = (read.GetInt32(Stock) >= read.GetInt32(Quantity)) ? true : false
                    };
                    StockRequests.Add(StockRequest);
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
            ProcessRequest();
        }

        private void PrintStockRequest()
        {
            Console.WriteLine("\nStock Requests\n");
            Console.WriteLine("{0,-5}{1,-20}{2,-25}{3,-10}{4,-15}{5,-20}", "ID", "Store", "Product", "Quantity", "Current Stock", "Stock Availability");
            foreach (var x in StockRequests)
            {
                Console.WriteLine("{0,-5}{1,-20}{2,-25}{3,-10}{4,-15}{5,-20}",
                                    x.RequestID,
                                    x.StoreName,
                                    x.ProductName,
                                    x.Quantity,
                                    x.Stock,
                                    x.Availability);
            }
        }

        private void ProcessRequest()
        {
            if(!StockRequests.Any())
            {
                Console.WriteLine("\nNo stock request.");
                return;
            }

            PrintStockRequest();
            while (true)
            {
                Console.Write("\nEnter request to process: ");
                var input = Console.ReadLine();
                Console.WriteLine();
                if (string.IsNullOrEmpty(input))
                {
                    StockRequests.Clear();
                    Console.WriteLine("No input.");
                    break;
                }
                if (!int.TryParse(input, out var id))
                {
                    Console.WriteLine("Invalid input.");
                    continue;
                }
                StockRequest request = GetRequest(id);
                if (request == null)
                {
                    Console.WriteLine("No such request.");
                    continue;
                }
                if (request.Availability == false)
                {
                    StockRequests.Clear();
                    Console.WriteLine("Do not have enough stock to fulfil the request.");
                    break;
                }
                ProcessStockRequest(request);
                Console.WriteLine("Stock request completed.");
                StockRequests.Clear();
                break;
            }
        }

        private void ProcessStockRequest(StockRequest request)
        {
            SqlConnection connection = null;
            SqlCommand dbDelete = null;
            try
            {
                var StoreID = GetStoreID(request);
                var ProductID = GetProductID(request);
                var Result = CheckRecord(StoreID, ProductID);
                
                DatabaseChange(request, StoreID, ProductID, Result);
                DatabaseUpdate(request, ProductID);

                connection = Driver.SQLConnection;
                connection.Open();
                dbDelete = connection.CreateCommand();
                dbDelete.CommandText = "DELETE FROM dbo.StockRequest WHERE StockRequestID = @RequestID";
                dbDelete.Parameters.AddWithValue("RequestID", request.RequestID);
                dbDelete.ExecuteNonQuery();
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
                dbDelete.Dispose();
                connection.Close();
            }
        }

        private String GetStoreID(StockRequest request)
        {
            SqlConnection connection = null;
            SqlCommand dbGetStoreID = null;
            String StoreID = null;
            try
            {
                connection = Driver.SQLConnection;
                connection.Open();
                dbGetStoreID = connection.CreateCommand();
                dbGetStoreID.CommandText = "SELECT StoreID FROM dbo.Store WHERE Name = @StoreName";
                dbGetStoreID.Parameters.AddWithValue("StoreName", request.StoreName);
                StoreID = dbGetStoreID.ExecuteScalar().ToString();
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
                dbGetStoreID.Dispose();
                connection.Close();
            }
            return StoreID;
        }

        private String GetProductID(StockRequest request)
        {
            SqlConnection connection = null;
            SqlCommand dbGetProductID = null;
            String ProductID = null;
            try
            {
                connection = Driver.SQLConnection;
                connection.Open();
                dbGetProductID = connection.CreateCommand();
                dbGetProductID.CommandText = "SELECT ProductID FROM dbo.Product WHERE Name = @ProductName";
                dbGetProductID.Parameters.AddWithValue("ProductName", request.ProductName);
                ProductID = dbGetProductID.ExecuteScalar().ToString();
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
                dbGetProductID.Dispose();
                connection.Close();
            }
            return ProductID;
        }

        private int GetStoreStockLevel(String StoreID, String ProductID)
        {
            SqlConnection connection = null;
            SqlCommand dbGetStoreStockLevel = null;
            int StoreStockLevel = 0;
            try
            {
                connection = Driver.SQLConnection;
                connection.Open();
                dbGetStoreStockLevel = connection.CreateCommand();
                dbGetStoreStockLevel.CommandText = "SELECT StockLevel FROM dbo.StoreInventory WHERE StoreID = @StoreID AND ProductID = @ProductID";
                dbGetStoreStockLevel.Parameters.AddWithValue("StoreID", StoreID);
                dbGetStoreStockLevel.Parameters.AddWithValue("ProductID", ProductID);
                StoreStockLevel = (int)dbGetStoreStockLevel.ExecuteScalar();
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
                if (dbGetStoreStockLevel != null)
                {
                    dbGetStoreStockLevel.Dispose();
                }
                connection.Close();
            }
            return StoreStockLevel;
        }

        private int GetOwnerStockLevel(String ProductID)
        {
            SqlConnection connection = null;
            SqlCommand dbGetOwnerStockLevel = null;
            int OwnerStockLevel = 0;
            try
            {
                connection = Driver.SQLConnection;
                connection.Open();
                dbGetOwnerStockLevel = connection.CreateCommand();
                dbGetOwnerStockLevel.CommandText = "SELECT StockLevel FROM dbo.OwnerInventory WHERE ProductID = @ProductID";
                dbGetOwnerStockLevel.Parameters.AddWithValue("ProductID", ProductID);
                OwnerStockLevel = (int)dbGetOwnerStockLevel.ExecuteScalar();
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
                if (dbGetOwnerStockLevel != null)
                {
                    dbGetOwnerStockLevel.Dispose();
                }
                connection.Close();
            }
            return OwnerStockLevel;
        }

        private int CheckRecord(String StoreID, String ProductID)
        {
            SqlConnection connection = null;
            SqlCommand dbCheck = null;
            int Result = 0;
            try
            {
                connection = Driver.SQLConnection;
                connection.Open();
                dbCheck = connection.CreateCommand();
                dbCheck.CommandText = "SELECT COUNT(*) FROM dbo.StoreInventory WHERE StoreID = @StoreID AND ProductID = @ProductID";
                dbCheck.Parameters.AddWithValue("StoreID", StoreID);
                dbCheck.Parameters.AddWithValue("ProductID", ProductID);
                Result = (int)dbCheck.ExecuteScalar();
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
                dbCheck.Dispose();
                connection.Close();
            }
            return Result;
        }

        private void DatabaseChange(StockRequest request, String StoreID, String ProductID, int Result)
        {
            SqlConnection connection = null;
            SqlCommand dbChange = null;
            try
            {
                if (Result != 0)
                {
                    var StoreStockLevel = GetStoreStockLevel(StoreID, ProductID);

                    connection = Driver.SQLConnection;
                    connection.Open();
                    var Quantity = StoreStockLevel + request.Quantity;
                    dbChange = connection.CreateCommand();
                    dbChange.CommandText = "UPDATE dbo.StoreInventory SET StockLevel = @Quantity WHERE StoreID = @StoreID AND ProductID = @ProductID";
                    dbChange.Parameters.AddWithValue("Quantity", Quantity);
                    dbChange.Parameters.AddWithValue("StoreID", StoreID);
                    dbChange.Parameters.AddWithValue("ProductID", ProductID);
                    dbChange.ExecuteNonQuery();
                }
                else if (Result == 0)
                {
                    connection = Driver.SQLConnection;
                    connection.Open();
                    dbChange = connection.CreateCommand();
                    dbChange.CommandText = "INSERT INTO dbo.StoreInventory (StoreID, ProductID, StockLevel) VALUES (@StoreID, @ProductID ,@Quantity)";
                    dbChange.Parameters.AddWithValue("Quantity", request.Quantity);
                    dbChange.Parameters.AddWithValue("StoreID", StoreID);
                    dbChange.Parameters.AddWithValue("ProductID", ProductID);
                    dbChange.ExecuteNonQuery();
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
                dbChange.Dispose();
                connection.Close();
            }
        }

        private void DatabaseUpdate(StockRequest request, String ProductID)
        {
            SqlConnection connection = null;
            SqlCommand dbUpdate = null;
            try
            {
                var OwnerStockLevel = GetOwnerStockLevel(ProductID);

                connection = Driver.SQLConnection;
                connection.Open();
                var Stock = OwnerStockLevel - request.Quantity;
                dbUpdate = connection.CreateCommand();
                dbUpdate.CommandText = "UPDATE dbo.OwnerInventory SET StockLevel = @Stock WHERE ProductID = @ProductID";
                dbUpdate.Parameters.AddWithValue("Stock", Stock);
                dbUpdate.Parameters.AddWithValue("ProductID", ProductID);
                dbUpdate.ExecuteNonQuery();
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
                dbUpdate.Dispose();
                connection.Close();
            }
        }

        private void DisplayOwnerInventory()
        {
            Console.WriteLine("\nOwner Inventory\n");
            GetOwnerInventory(OwnerInventory);
            if (!OwnerInventory.Any())
            {
                Console.WriteLine("\nNo inventory in owner.");
            }
            else
            {
                PrintOwnerInventory();
            }
            OwnerInventory.Clear();
        }

        public void GetOwnerInventory(List<Inventory> inventories)
        {
            SqlConnection connection = null;
            SqlCommand query = null;
            SqlDataReader read = null;
            try
            {
                connection = Driver.SQLConnection;
                query = new SqlCommand("SELECT oi.ProductID, p.Name, oi.StockLevel From dbo.OwnerInventory oi JOIN dbo.Product p ON oi.ProductID = p.ProductID;", connection);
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

        private void PrintOwnerInventory()
        {
            Console.WriteLine("{0,-5} {1,-25} {2,-35}", "ID", "Product", "Current Stock");
            foreach (var x in OwnerInventory)
            {
                Console.WriteLine("{0,-5} {1,-25} {2,-35}",
                                    x.ProductID,
                                    x.ProductName,
                                    x.Stock);
            }
        }

        private void ResetStock()
        {
            Console.WriteLine("\nReset Stock\nProduct stock will be reset to 20.\n");
            GetOwnerInventory(OwnerInventory);
            PrintOwnerInventory();
            while (true)
            {
                Console.Write("\nEnter product ID to reset: ");
                var input = Console.ReadLine();
                Console.WriteLine();
                if (string.IsNullOrEmpty(input))
                {
                    OwnerInventory.Clear();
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
                if (item.Stock >= 20)
                {
                    OwnerInventory.Clear();
                    Console.WriteLine(item.ProductName + " already has enough stock.");
                    break;
                }
                ResetInventoryItemStock(item);
                Console.WriteLine(item.ProductName + " stock level has been reset to 20.");
                OwnerInventory.Clear();
                break;
            }
        }

        private void ResetInventoryItemStock(Inventory item)
        {
            SqlConnection connection = null;
            SqlCommand command = null;
            try
            {
                connection = Driver.SQLConnection;
                connection.Open();
                command = connection.CreateCommand();
                command.CommandText = "UPDATE dbo.OwnerInventory SET StockLevel = 20 WHERE ProductID = @ProductID";
                command.Parameters.AddWithValue("ProductID", item.ProductID);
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

        private void ReturnToMainMenu()
        {

        }
    }
}
