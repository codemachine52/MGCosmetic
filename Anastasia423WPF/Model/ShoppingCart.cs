using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Anastasia423WPF.Model
{
    /// <summary>
    /// Корзина покупок с разделением и сохранением по ID пользователя.
    /// Данные сохраняются в %AppData%\MGCosmetic\carts.txt, поэтому у каждого
    /// пользователя своя корзина, которая не теряется при выходе из аккаунта и перезапуске.
    /// </summary>
    public static class ShoppingCart
    {
        private static readonly string CartsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MGCosmetic",
            "carts.txt");

        // userId -> (productId -> count)
        private static readonly Dictionary<int, Dictionary<int, int>> UserCarts =
            new Dictionary<int, Dictionary<int, int>>();

        private static bool _fileLoaded;

        public static int? CurrentUserId { get; private set; }

        public static List<Product> Items { get; private set; } = new List<Product>();

        /// <summary>Загружает корзину указанного пользователя по его ID.</summary>
        public static void LoadForUser(int userId)
        {
            EnsureLoaded();

            ResetInMemoryCounts();
            Items.Clear();
            CurrentUserId = userId;

            if (!UserCarts.TryGetValue(userId, out var savedItems) || savedItems.Count == 0)
            {
                return;
            }

            bool changed = false;
            var toRemove = new List<int>();

            foreach (var entry in savedItems.ToList())
            {
                int productId = entry.Key;
                int savedCount = entry.Value;

                var product = Core.Context.Product.Find(productId);
                if (product == null || !product.IsActive || product.Quantity <= 0)
                {
                    toRemove.Add(productId);
                    changed = true;
                    continue;
                }

                int actualCount = savedCount;
                if (actualCount < 1)
                {
                    actualCount = 1;
                    changed = true;
                }
                else if (actualCount > product.Quantity)
                {
                    actualCount = product.Quantity;
                    changed = true;
                }

                if (savedItems[productId] != actualCount)
                {
                    savedItems[productId] = actualCount;
                }

                product.CountProd = actualCount;
                Items.Add(product);
            }

            foreach (int id in toRemove)
            {
                savedItems.Remove(id);
            }

            if (savedItems.Count == 0)
            {
                UserCarts.Remove(userId);
                changed = true;
            }

            if (changed)
            {
                SaveToFile();
            }
        }

        /// <summary>
        /// Выгружает текущую корзину из памяти при выходе из аккаунта,
        /// но сохраняет её за пользователем для следующего входа.
        /// </summary>
        public static void UnloadCurrentUser()
        {
            ResetInMemoryCounts();
            Items.Clear();
            CurrentUserId = null;
        }

        /// <summary>
        /// Добавляет товар в корзину пользователя.
        /// Возвращает false, если в корзине уже всё доступное на складе количество.
        /// </summary>
        public static bool Add(Product product, int userId)
        {
            if (product == null) return false;

            if (CurrentUserId != userId)
            {
                LoadForUser(userId);
            }

            var existing = Items.FirstOrDefault(p => p.ID == product.ID);
            int count = existing != null ? existing.CountProd : 0;

            if (count >= product.Quantity)
            {
                return false;
            }

            if (existing != null)
            {
                existing.CountProd++;
            }
            else
            {
                product.CountProd = 1;
                Items.Add(product);
            }

            SyncCurrentUserAndSave();
            return true;
        }

        /// <summary>Увеличивает количество товара в корзине текущего пользователя.</summary>
        public static bool Increment(Product product)
        {
            if (product == null || product.CountProd >= product.Quantity)
            {
                return false;
            }

            product.CountProd++;
            SyncCurrentUserAndSave();
            return true;
        }

        /// <summary>Уменьшает количество товара в корзине текущего пользователя (минимум 1).</summary>
        public static void Decrement(Product product)
        {
            if (product == null || product.CountProd <= 1)
            {
                return;
            }

            product.CountProd--;
            SyncCurrentUserAndSave();
        }

        /// <summary>Удаляет позицию из корзины текущего пользователя.</summary>
        public static void Remove(Product product)
        {
            if (product == null) return;

            product.CountProd = 1;
            Items.RemoveAll(p => p.ID == product.ID);
            SyncCurrentUserAndSave();
        }

        /// <summary>Полностью очищает корзину текущего пользователя (после оформления заказа).</summary>
        public static void ClearCurrentUser()
        {
            EnsureLoaded();

            ResetInMemoryCounts();
            Items.Clear();

            if (CurrentUserId.HasValue)
            {
                UserCarts.Remove(CurrentUserId.Value);
                SaveToFile();
            }
        }

        /// <summary>Удаляет товар из корзин всех пользователей (при удалении товара админом).</summary>
        public static void RemoveProductEverywhere(int productId)
        {
            EnsureLoaded();

            foreach (var item in Items.Where(p => p.ID == productId))
            {
                item.CountProd = 1;
            }
            Items.RemoveAll(p => p.ID == productId);

            bool changed = false;
            foreach (var userId in UserCarts.Keys.ToList())
            {
                if (UserCarts[userId].Remove(productId))
                {
                    changed = true;
                    if (UserCarts[userId].Count == 0)
                    {
                        UserCarts.Remove(userId);
                    }
                }
            }

            if (changed)
            {
                SaveToFile();
            }
        }

        private static void ResetInMemoryCounts()
        {
            foreach (var item in Items)
            {
                item.CountProd = 1;
            }
        }

        private static void SyncCurrentUserAndSave()
        {
            if (!CurrentUserId.HasValue) return;

            EnsureLoaded();

            if (Items.Count == 0)
            {
                UserCarts.Remove(CurrentUserId.Value);
            }
            else
            {
                var map = new Dictionary<int, int>();
                foreach (var item in Items)
                {
                    map[item.ID] = item.CountProd;
                }
                UserCarts[CurrentUserId.Value] = map;
            }

            SaveToFile();
        }

        private static void EnsureLoaded()
        {
            if (_fileLoaded) return;
            _fileLoaded = true;

            try
            {
                if (!File.Exists(CartsFilePath)) return;

                foreach (string rawLine in File.ReadAllLines(CartsFilePath))
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line)) continue;

                    string[] parts = line.Split(':');
                    if (parts.Length != 2) continue;

                    if (!int.TryParse(parts[0], out int userId)) continue;

                    var map = new Dictionary<int, int>();
                    string[] pairs = parts[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string pair in pairs)
                    {
                        string[] kv = pair.Split('=');
                        if (kv.Length == 2 &&
                            int.TryParse(kv[0], out int prodId) &&
                            int.TryParse(kv[1], out int qty) &&
                            qty > 0)
                        {
                            map[prodId] = qty;
                        }
                    }

                    if (map.Count > 0)
                    {
                        UserCarts[userId] = map;
                    }
                }
            }
            catch (Exception)
            {
                // Если файл повреждён или недоступен — работаем с пустым словарём в памяти.
            }
        }

        private static void SaveToFile()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CartsFilePath));
                var lines = new List<string>();
                foreach (var userEntry in UserCarts)
                {
                    if (userEntry.Value.Count == 0) continue;
                    string itemsPart = string.Join(",", userEntry.Value.Select(kv => $"{kv.Key}={kv.Value}"));
                    lines.Add($"{userEntry.Key}:{itemsPart}");
                }
                File.WriteAllLines(CartsFilePath, lines);
            }
            catch (Exception)
            {
                // Ошибка записи на диск не должна мешать работе приложения.
            }
        }
    }
}
