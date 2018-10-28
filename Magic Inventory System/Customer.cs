using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace MagicInventorySystem
{
    class Customer
    {
        List<Store> Stores = new List<Store>();
        List<Inventory> StoreInventory = new List<Inventory>();

        public Store GetStore(int StoreID) => Stores.FirstOrDefault(x => x.StoreID == StoreID);
        public Inventory GetItem(int ProductID) => StoreInventory.FirstOrDefault(x => x.ProductID == ProductID);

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

        private void DisplayCustomerMenu(Store store)
        {
            Console.WriteLine();
            Console.WriteLine("Welcome to Marvelous Magic (Retail - {0})", store.StoreName);
            Console.WriteLine("==========================");
            Console.WriteLine("1. Display Products");
            Console.WriteLine("2. Return to Main Menu");
            Console.WriteLine();
        }

        private void DisplayOption(Store store)
        {
            String menuInput;
            int menuSelection = 0;

            do
            {
                DisplayCustomerMenu(store);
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
                        DisplayProducts(store);
                        break;
                    case '2':
                        ReturnToMainMenu();
                        break;
                    default:
                        Console.WriteLine("\nInvalid input. Please try again.");
                        break;
                }
            } while (menuSelection != '2');
        }

        private void DisplayProducts(Store store)
        {
            FranchiseHolder franchiseHolder = new FranchiseHolder();
            franchiseHolder.GetStoreInventory(store, StoreInventory);

            Console.WriteLine("\nInventory");
            if (!StoreInventory.Any())
            {
                Console.WriteLine("\nNo inventory in store.");
            }
            else
            {
                PrintProducts(store);
            }
            StoreInventory.Clear();
        }

        private void PrintProducts(Store store)
        {
            const int pageSize = 3;
            int pageOffset = 0;
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("{0,-5} {1,-25} {2,-35}", "ID", "Product", "Current Stock");

                // Reference: Use tutor's sample code to implement paged printing
                foreach (var x in StoreInventory.Skip(pageOffset).Take(pageSize))
                {
                    Console.WriteLine("{0,-5} {1,-25} {2,-35}",
                                    x.ProductID,
                                    x.ProductName,
                                    x.Stock);
                }
                Console.Write("\n[Legend: 'N' Next Page | 'R' Return to Menu]\n");
                Console.Write("\nEnter product ID to purchase or function: ");
                var input = Console.ReadLine();
                if (string.IsNullOrEmpty(input))
                {
                    StoreInventory.Clear();
                    Console.WriteLine("\nNo input.");
                    break;
                }
                if (input.ToUpper() == "N")
                {
                    pageOffset += pageSize;
                    if (pageOffset >= StoreInventory.Count)
                    {
                        pageOffset = 0;
                    }
                    continue;
                }
                if (input.ToUpper() == "R")
                {
                    StoreInventory.Clear();
                    break;
                }
                if (!int.TryParse(input, out var id))
                {
                    Console.WriteLine("\nInvalid input.");
                    continue;
                }
                Inventory item = GetItem(id);
                if (item == null)
                {
                    Console.WriteLine("\nNo such item in this store.");
                    continue;
                }
                if (id > pageOffset + pageSize)
                {
                    Console.WriteLine("\nThe list doesn't show this item.");
                    continue;
                }
                ProcessPurchase(store, item);
                break;
            }
        }

        private void ProcessPurchase(Store store, Inventory item)
        {
            while (true)
            {
                Console.Write("\nEnter quantity to purchase: ");
                var input = Console.ReadLine();
                if (string.IsNullOrEmpty(input))
                {
                    Console.WriteLine("\nNo input.");
                    break;
                }
                if (!int.TryParse(input, out var quantity))
                {
                    Console.WriteLine("\nInvalid input. The input must be numerical.");
                    break;
                }
                if (quantity < 0)
                {
                    Console.WriteLine("\nInvalid input. The input must be greater than zero.");
                    break;
                }
                if (quantity == 0)
                {
                    Console.WriteLine("\nSorry, we cannot process ZERO purchase.");
                    break;
                }
                if (quantity > item.Stock)
                {
                    Console.WriteLine("\n{0} doesn't have enough stock to fulfil the purchase.", item.ProductName);
                    break;
                }
                UpdateDatabase(store, item, quantity);
                Console.WriteLine("\nPurchased {0} of {1}.", quantity, item.ProductName);
                break;
            }
        }

        private void UpdateDatabase(Store store, Inventory item, int quantity)
        {
            SqlConnection connection = null;
            SqlCommand command = null;
            try
            {
                var Quantity = item.Stock - quantity;
                connection = Driver.SQLConnection;
                connection.Open();
                command = connection.CreateCommand();
                command.CommandText = "UPDATE dbo.StoreInventory SET StockLevel = @Quantity WHERE StoreID = @StoreID AND ProductID = @ProductID";
                command.Parameters.AddWithValue("StoreID", store.StoreID);
                command.Parameters.AddWithValue("ProductID", item.ProductID);
                command.Parameters.AddWithValue("Quantity", Quantity);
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
