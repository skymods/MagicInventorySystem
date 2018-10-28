using System;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace MagicInventorySystem
{
    class Driver
    {
        private static IConfigurationRoot Configuration { get; } = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
        public static String ConnectionString { get; } = Configuration["connectionString"];
        public static SqlConnection SQLConnection = new SqlConnection(ConnectionString);

        private static void Main(string[] args)
        {
            MainMenu menu = new MainMenu();
            menu.Run();
        }
    }
}
