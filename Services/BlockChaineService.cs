using ConsoleApp1.Models;

namespace ConsoleApp1.Services
{
    public class BlockChaineService
    {
        public int MaxReorgDepth { get; set; } = 5;
        public List<Block> chain { get; set; }

        public List<transaction> pendingTransactions { get; set; }
        public decimal MaxTransactionPerBlock { get; set; } = 5;
        public int miningReward { get; set; } = 50;
        public int Difficulty { get; set; } = 3;
        private readonly HashingService hashingService;
        private readonly int _adjustmentInterval = 5;
        private readonly int _blockGenerationInterval = 10;

        private readonly MiningService _miningService;

        private readonly TransaktionServise _transaktionServise;
        private readonly BlockChainFileService _blockChainFileService;
        private readonly MempoolFileService _mempoolFileService;



        public BlockChaineService(BlockChainFileService blockChainFileService)
        {
            this._transaktionServise = new TransaktionServise(new WalletService());
            this.chain = new List<Block>();
            this.hashingService = new HashingService();
            this._miningService = new MiningService();
            this.CreateGenesisBlock();
            pendingTransactions = new List<transaction>();
            _blockChainFileService =  blockChainFileService;
            _mempoolFileService = new MempoolFileService();



            var loadedChain = _blockChainFileService.LoadBlockchain();
            if (loadedChain.Any())
            {
                this.chain = loadedChain;
            }

            var loadedMempool = _mempoolFileService.LoadMempool();
            if (loadedMempool.Any())
            {
                this.pendingTransactions = loadedMempool;
            }
        }

        private void CreateGenesisBlock()
        {
            var genesisBlock = new Block(0, new List<transaction>(), "0");
            genesisBlock.timestamp = new DateTime(2024, 1, 1);
            genesisBlock.hash = this.hashingService.ComputeHash(genesisBlock);
            this.chain.Add(genesisBlock);
        }

        //public void AddBlock(List<transaction> transactions)
        //{
        //    foreach (var transaction in transactions) {
        //        if (!_transaktionServise.ValidateTransaction(transaction).isValid)
        //        {
        //            throw new Exception($"Invalid transaction from {transaction.from} to {transaction.to} for amount {transaction.amount}");
        //        }
        //    }
        //    var previousBlock = this.chain.Last();
        //    var newBlock = new Block(previousBlock.index + 1, transactions, previousBlock.hash);
        //    newBlock.Difficulty = this.Difficulty;
        //    _miningService.MineBlock(newBlock, Difficulty);

        //    this.chain.Add(newBlock);
        //    if (newBlock.index % _adjustmentInterval == 0)
        //    {
        //        AdjustDifficulty();
        //    }
        //}
        public Block MinePendingTransactions(string minerAddress)
        {
            var previousBlock = this.chain.Last();
            var tx = pendingTransactions.OrderByDescending(t => t.fee).Take((int)MaxTransactionPerBlock).ToList();
            var rewardTransaction = new transaction("coinbase", minerAddress, miningReward + tx.Sum(t => t.fee), 0);
            tx.Add(rewardTransaction);


            var newBlock = new Block(previousBlock.index + 1, tx, previousBlock.hash);
            newBlock.Difficulty = this.Difficulty;
            _miningService.MineBlock(newBlock, Difficulty);
            chain.Add(newBlock);
            _blockChainFileService.SaveChain(chain);

            foreach (var transaction in tx)
            {
                pendingTransactions.Remove(transaction);
            }



            if (newBlock.index % _adjustmentInterval == 0)
            {
                AdjustDifficulty();
            }
            return newBlock;
        }


        public void AddTransaction(transaction transaction)
        {
            if (!_transaktionServise.ValidateTransaction(transaction).isValid)
            {
                throw new Exception($"Invalid transaction from {transaction.from} to {transaction.to} for amount {transaction.amount}");
            }

            if (transaction.from != "coinbase")
            {
                decimal senderBalance = GetPendingBalance(transaction.from);
                if (senderBalance < transaction.amount + transaction.fee)
                {
                    throw new Exception($"Insufficient balance for transaction from {transaction.from} to {transaction.to}");
                }
            }
            pendingTransactions.Add(transaction);
            _mempoolFileService.SaveMempool(pendingTransactions);
        }


        private void AdjustDifficulty()
        {
            var recentBlocks = this.chain.Where(b => b.index > 0).TakeLast(_adjustmentInterval).ToList();
            if (recentBlocks.Count == 0)
                return;
            double averageMiningTime = recentBlocks.Average(x => (x.timestamp - this.chain[x.index - 1].timestamp).TotalSeconds);
            if (averageMiningTime < _blockGenerationInterval / 2)
            {
                Difficulty++;
            }
            else if (averageMiningTime > _blockGenerationInterval * 2 && Difficulty > 1)
            {
                Difficulty = Math.Max(1, Difficulty - 1);
            }
        }
        public decimal GetBalance(string address)
        {
            decimal balance = 0;
            foreach (var block in this.chain)
            {
                foreach (var transaction in block.transactions)
                {
                    if (transaction.from == address)
                    {
                        balance -= (transaction.amount + transaction.fee);
                    }
                    if (transaction.to == address)
                    {
                        balance += transaction.amount;
                    }
                }
            }
            return balance;
        }
        public decimal GetPendingBalance(string address)
        {
            decimal pendingbalance = 0;
            foreach (var transaction in pendingTransactions)
            {
                if (transaction.from == address)
                {
                    pendingbalance -= (transaction.amount + transaction.fee);
                }
                if (transaction.to == address)
                {
                    pendingbalance += transaction.amount;
                }
            }
            return pendingbalance + GetBalance(address);
        }
        public bool IsChainValid(List<Block> chain)
        {
            if (chain == null || chain.Count == 0)
                return false;

            for (int i = 1; i < chain.Count; i++)
            {
                var currentBlock = chain[i];
                var previousBlock = chain[i - 1];
                if (currentBlock.hash != this.hashingService.ComputeHash(currentBlock))
                    return false;
                if (currentBlock.previousHash != previousBlock.hash)
                    return false;
                if (!currentBlock.hash.StartsWith(new string('0', currentBlock.Difficulty)))
                    return false;
                if (!(currentBlock.timestamp > previousBlock.timestamp))
                    return false;
                if (currentBlock.timestamp > DateTime.Now.AddHours(2))
                    return false;
            }

            return true;
        }
        public int GetTransactionConfirmations(string transactionId)
        {
            int confirmations = 0;
            foreach (var block in this.chain)
            {
                if (block.transactions.Any(t => t.id == transactionId))
                {
                    confirmations = this.chain.Count - block.index;
                    break;
                }
            }
            return confirmations;
        }
        public decimal GetSafeBalance(string address, int requiredConfirmations = 3)
        {
            decimal safeBalance = 0;
            foreach (var block in this.chain)
            {
                if (this.chain.Count - block.index >= requiredConfirmations)
                {
                    foreach (var transaction in block.transactions)
                    {
                        if (transaction.from == address)
                        {
                            safeBalance -= (transaction.amount + transaction.fee);
                        }
                        if (transaction.to == address)
                        {
                            safeBalance += transaction.amount;
                        }
                    }
                }
            }
            return safeBalance;
        }
        public bool TryAddBlockFromPeer(Block Block)
        {
            var lastBlock = this.chain.Last();
            if (Block.previousHash != lastBlock.hash)
                return false;
            if (Block.hash != this.hashingService.ComputeHash(Block))
                return false;
            if (!Block.hash.StartsWith(new string('0', Block.Difficulty)))
                return false;
            if (!(Block.timestamp > lastBlock.timestamp))
                return false;
            if (Block.timestamp > DateTime.Now.AddHours(2))
                return false;

            foreach (var transaction in Block.transactions)
            {
                if (!_transaktionServise.ValidateTransaction(transaction).isValid)
                {
                    return false;
                }
            }
            this.chain.Add(Block);
            foreach (var transaction in Block.transactions)
            {
                pendingTransactions.Remove(transaction);
            }
            _blockChainFileService.SaveChain(chain);
            return true;
        }

        public bool ResolveConflicts(List<Block> peerChain)
        {
            if (peerChain == null)
                return false;

            if (peerChain.Count > this.chain.Count && IsChainValid(peerChain) && peerChain.Sum(b => b.Difficulty) > this.chain.Sum(b => b.Difficulty))
            {
                int minLen = Math.Min(peerChain.Count, this.chain.Count);
                int forkIndex = 0;
                for (int i = 0; i < minLen; i++)
                {
                    if (this.chain[i].hash == peerChain[i].hash)
                    {
                        forkIndex = i;
                    }
                    else
                    {
                        break;
                    }
                }
                int depth = this.chain.Count - forkIndex;
                if (depth > this.MaxReorgDepth)
                {
                    Console.WriteLine("Rejected: Attempted deep reorganization. Local blocks are already finalized.");
                    return false;
                }

                this.chain = peerChain;
                _blockChainFileService.SaveChain(chain);
                return true;
            }
            return false;
        }


    }
}
