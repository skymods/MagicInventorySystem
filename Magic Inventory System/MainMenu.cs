using System;

namespace MagicInventorySystem
{
    class MainMenu
    {
        public void Run()
        {
            String menuInput;
            int menuSelection = 0;

            do
            {
                DisplayMainMenu();
                Console.Write("Enter an option: ");
                menuInput = Console.ReadLine();

                if (menuInput.Length != 1)
                {
                    Console.WriteLine("\nInvalid input. Please try again.");
                    continue;
                }

                menuSelection = menuInput[0];

                switch(menuSelection)
                {
                    case '1':
                        Owner owner = new Owner();
                        owner.Run();
                        break;
                    case '2':
                        FranchiseHolder franchiseHolder = new FranchiseHolder();
                        franchiseHolder.Run();
                        break;
                    case '3':
                        Customer customer = new Customer();
                        customer.Run();
                        break;
                    case '4':
                        Console.WriteLine("\nSystem exited!");
                        Environment.Exit(0);
                        break;
                    default:
                        Console.WriteLine("\nInvalid input. Please try again.");
                        break;
                }
            } while (menuSelection != '4');
        }

        private void DisplayMainMenu()
        {
            Console.WriteLine();
            Console.WriteLine("Welcome to Marvelous Magic");
            Console.WriteLine("==========================");
            Console.WriteLine("1. Owner");
            Console.WriteLine("2. Franchise Holder");
            Console.WriteLine("3. Customer");
            Console.WriteLine("4. Quit");
            Console.WriteLine();
        }
    }
}
