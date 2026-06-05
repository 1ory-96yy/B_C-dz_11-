using ConsoleApp1.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace ConsoleApp1.Services
{
    public class WalletService
    {
        public Wallet GetOrCreateWallet(string name)
        {
            var _walletPath = $"{name}_wallet.json";
            if (System.IO.File.Exists(_walletPath))
            {
                var json = System.IO.File.ReadAllText(_walletPath);
                var wallet = System.Text.Json.JsonSerializer.Deserialize<Wallet>(json);
                if (wallet != null)
                {
                    return wallet;
                }
            }
            var newWallet = CreateWallet(name); 
            var newWalletJson = System.Text.Json.JsonSerializer.Serialize(newWallet);
            System.IO.File.WriteAllText(_walletPath, newWalletJson);
            return newWallet;

        }
        public Wallet CreateWallet(string name)
        {
            using var ecdsa = System.Security.Cryptography.ECDsa.Create();
            var publicKey = ecdsa.ExportSubjectPublicKeyInfo();
            var privateKey = ecdsa.ExportECPrivateKey();

            var address = new string(Convert.ToBase64String(publicKey).TakeLast(32).ToArray());
            return new Wallet(name, address, publicKey, privateKey);
        }
        public bool VerifySignature(byte[] data, byte[] signature, byte[] publicKey)
        {
            using var ecdsa = System.Security.Cryptography.ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(publicKey, out _);
            return ecdsa.VerifyData(data, signature, System.Security.Cryptography.HashAlgorithmName.SHA256);
        }
    }
}
