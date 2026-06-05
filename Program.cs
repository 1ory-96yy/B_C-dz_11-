using ConsoleApp1.Models;
using ConsoleApp1.Services;
namespace ConsoleApp1
{
    internal class Program
    {
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "simulate")
            {
                Console.WriteLine("Starting simulation of 51% attack / deep reorg...");
                var nodeA = new BlockChaineService(new BlockChainFileService(5001));
                var nodeB = new BlockChaineService(new BlockChainFileService(5002));

                Console.WriteLine("NodeA (honest) mining 6 blocks...");
                for (int i = 0; i < 6; i++)
                {
                    nodeA.MinePendingTransactions("minerA");
                }
                Console.WriteLine($"NodeA chain length: {nodeA.chain.Count}");

                Console.WriteLine("NodeB (attacker) mining 8-block private fork from genesis...");
                for (int i = 0; i < 8; i++)
                {
                    nodeB.MinePendingTransactions("minerB");
                }
                Console.WriteLine($"NodeB chain length: {nodeB.chain.Count}");
                Console.WriteLine("NodeB broadcasting its chain to NodeA (ResolveConflicts)...");
                bool replaced = nodeA.ResolveConflicts(nodeB.chain);
                Console.WriteLine($"ResolveConflicts returned: {replaced}");
                Console.WriteLine($"NodeA chain length after ResolveConflicts: {nodeA.chain.Count}");
                Console.WriteLine("Simulation finished.");
                return;
            }
            Console.WriteLine("MY:");
            int myport = int.Parse(Console.ReadLine());
            Console.WriteLine("Client:");
            int nodeport = int.Parse(Console.ReadLine());

            var blocckChain = new BlockChaineService(new BlockChainFileService(myport));
            var displayService = new BlockChainDisplayService();
            var transactionService = new TransaktionServise(new WalletService());
            var p2pNetworkService = new P2PNetworkService(myport, blocckChain,new List<PeerInfo> { new PeerInfo("localhost",nodeport)});
            var program = new Program();

            var AliceWallet = new WalletService().GetOrCreateWallet("Alice");
            var BobWallet = new WalletService().GetOrCreateWallet("Bob");

            while (true)
            {
                Console.WriteLine($"Bob wallet {BobWallet.address}");
                Console.WriteLine($"Alice wallet {AliceWallet.address}");
                Console.WriteLine("1. Create Transaction");
                Console.WriteLine("2. Mine Pending Transactions");
                Console.WriteLine("3. Display Blockchain");
                Console.WriteLine($"4. Bob's Balance");
                Console.WriteLine($"5. Alice's Balance");
                Console.WriteLine("6. Show Mempool");
                Console.WriteLine("7. Show Transaction Confirmations");
                Console.WriteLine("8. test");
                var choice = Console.ReadLine();
                Console.Clear();
                switch (choice)
                {
                    case "0":
                        p2pNetworkService.Start();
                        Console.WriteLine("P2P Network started...");
                        var getChainMsg = new P2PMessage("REQUEST_CHAIN", "");
                        p2pNetworkService.BroadcastMessageAsync(getChainMsg);
                        break;
                    case "1":
                        Console.WriteLine("Fee:");
                        var feeinput = Console.ReadLine();
                        blocckChain.AddTransaction(transactionService.CreateTransaction(BobWallet, AliceWallet.address, 10, decimal.Parse(feeinput)));
                        break;
                    case "2":
                        blocckChain.MinePendingTransactions(BobWallet.address);
                        p2pNetworkService.BroadcastBlockAsync(blocckChain.chain.Last());
                        break;
                    case "3":
                        displayService.printChain(blocckChain.chain);
                        displayService.printChainValidity(blocckChain.IsChainValid(blocckChain.chain));
                        break;
                    case "4":
                        Console.WriteLine($"Bob`s balance: {blocckChain.GetSafeBalance(BobWallet.address)}");
                        break;
                    case "5":
                        Console.WriteLine($"Alice`s balance: {blocckChain.GetSafeBalance(AliceWallet.address)}");
                        break;
                    case "6":
                        displayService.printMempool(blocckChain.pendingTransactions);
                        break;
                    case "7":
                        Console.WriteLine("Enter Transaction ID:");
                        var txId = Console.ReadLine();
                        Console.WriteLine($"Transaction confirmations: {blocckChain.GetTransactionConfirmations(txId)}");
                        break;
                    case "8":
                        Console.WriteLine("Starting simulation of 51% attack / deep reorg...");
                        var nodeA = new BlockChaineService(new BlockChainFileService(5001));
                        var nodeB = new BlockChaineService(new BlockChainFileService(5002));

                        Console.WriteLine("NodeA (honest) mining 6 blocks...");
                        for (int i = 0; i < 6; i++)
                        {
                            nodeA.MinePendingTransactions("minerA");
                        }
                        Console.WriteLine($"NodeA chain length: {nodeA.chain.Count}");

                        Console.WriteLine("NodeB (attacker) mining 8-block private fork from genesis...");
                        for (int i = 0; i < 8; i++)
                        {
                            nodeB.MinePendingTransactions("minerB");
                        }
                        Console.WriteLine($"NodeB chain length: {nodeB.chain.Count}");

                        Console.WriteLine("NodeB broadcasting its chain to NodeA (ResolveConflicts)...");
                        bool replaced = nodeA.ResolveConflicts(nodeB.chain);
                        Console.WriteLine($"ResolveConflicts returned: {replaced}");
                        Console.WriteLine($"NodeA chain length after ResolveConflicts: {nodeA.chain.Count}");
                        Console.WriteLine("Simulation finished.");
                        break;
                    default:
                        Console.WriteLine("Invalid choice. Please try again.");
                        break;
                }
            }
        }

        
    }
}
