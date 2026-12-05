using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
namespace RiseOn.Achievement.Cloud {
    internal sealed class CloudReceipt {
        internal const string Namespace = "RiseOn.Achievement.Cloud.v1";
        internal string owner = "";
        internal readonly Dictionary<string, long> acknowledged = new(StringComparer.Ordinal);
        internal static string Owner(RiseOn.Auth.AuthPlatform platform, string id) {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(platform + "/" + id)));
        }
        internal byte[] Encode() {
            using var memory = new MemoryStream(); using var writer = new BinaryWriter(memory, Encoding.UTF8, true);
            writer.Write(1); writer.Write(owner); writer.Write(acknowledged.Count);
            foreach (var pair in acknowledged.OrderBy(x => x.Key, StringComparer.Ordinal)) { writer.Write(pair.Key); writer.Write(pair.Value); }
            return memory.ToArray();
        }
        internal static CloudReceipt Decode(byte[] bytes) {
            var receipt = new CloudReceipt(); if (bytes.Length is 0) return receipt;
            using var memory = new MemoryStream(bytes, false); using var reader = new BinaryReader(memory, Encoding.UTF8);
            if (reader.ReadInt32() is not 1) throw new InvalidDataException("Unsupported Achievement cloud receipt schema.");
            receipt.owner = reader.ReadString(); var count = reader.ReadInt32();
            if (count < 0 || count > bytes.Length / 9) throw new InvalidDataException("Invalid Achievement cloud receipt count.");
            for (var i = 0; i < count; i++) { var key = reader.ReadString(); var steps = reader.ReadInt64(); if (steps < 0) throw new InvalidDataException("Invalid acknowledged total."); receipt.acknowledged.Add(key, steps); }
            if (memory.Position != memory.Length || string.IsNullOrEmpty(receipt.owner)) throw new InvalidDataException("Invalid Achievement cloud receipt.");
            return receipt;
        }
        internal static int Percent(long steps, long target) {
            if (target < 1 || steps < 0 || steps > target) throw new ArgumentOutOfRangeException(nameof(steps));
            return (int)decimal.Floor(100m * steps / target);
        }
    }
}