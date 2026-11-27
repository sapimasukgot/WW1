using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    /// <summary>
    /// Status runtime seorang komandan/jenderal di kampanye 1914.
    /// Mencakup jenderal historis (generals.json) maupun hasil promosi dinamis (name_pools.json).
    /// </summary>
    public class GeneralRuntimeState
    {
        public string Id;
        public string Name;
        public string CountryId;
        public string Role;
        public string Specialty; // Offensive, Defensive, Spy
        public int AttackBonus;
        public int DefenseBonus;
        public int SpyBonus;
        public string HatAccessory;
        public string MustacheStyle;
        public string PortraitId;
        public string AssignedProvinceId;
        public int BattlesFought;
        public int BattlesWon;
        public bool IsAlive = true;
        public bool IsProcedural;
    }

    /// <summary>
    /// Mengelola penugasan jenderal ke provinsi/pasukan serta promosi prajurit baru
    /// setiap 10 pertempuran berdasarkan kolam nama demografis (name_pools.json).
    /// </summary>
    public class GeneralManager : MonoBehaviour
    {
        public static GeneralManager Instance { get; private set; }

        public Dictionary<string, GeneralRuntimeState> Generals { get; } = new();
        private readonly Dictionary<string, int> _battleCountSinceLastPromotion = new();
        private readonly System.Random _rng = new();

        public event Action<GeneralRuntimeState> OnGeneralPromoted;
        public event Action OnGeneralsChanged;

        private bool _initialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            InitializeFromDatabase();
        }

        public void InitializeFromDatabase()
        {
            Generals.Clear();
            _battleCountSinceLastPromotion.Clear();

            var loader = GameDataLoader.Instance;
            var world = WorldStateManager.Instance;
            if (loader?.GeneralsDb?.generals == null || world == null) return;

            foreach (var p in world.ProvinceList)
            {
                p.AssignedGeneralId = string.Empty;
                p.GarrisonCommander = GenerateLocalizedLieutenant(p.OwnerCountryId, p.Data.id);
            }

            foreach (var g in loader.GeneralsDb.generals)
            {
                var state = new GeneralRuntimeState
                {
                    Id = g.id,
                    Name = g.name,
                    CountryId = g.country_id,
                    Role = g.role,
                    Specialty = g.specialty,
                    AttackBonus = g.attack_bonus,
                    DefenseBonus = g.defense_bonus,
                    SpyBonus = g.spy_bonus,
                    HatAccessory = g.hat_accessory,
                    MustacheStyle = g.mustache_style,
                    PortraitId = g.portrait_id,
                    AssignedProvinceId = string.Empty,
                    IsAlive = true,
                    IsProcedural = false
                };

                if (!string.IsNullOrEmpty(g.starting_province_id) &&
                    world.Provinces.TryGetValue(g.starting_province_id, out var startProv) &&
                    startProv.OwnerCountryId == g.country_id &&
                    string.IsNullOrEmpty(startProv.AssignedGeneralId))
                {
                    state.AssignedProvinceId = startProv.Data.id;
                    startProv.AssignedGeneralId = state.Id;
                }

                Generals[state.Id] = state;
            }

            OnGeneralsChanged?.Invoke();
        }

        public GeneralRuntimeState GetGeneralInProvince(string provinceId)
        {
            var world = WorldStateManager.Instance;
            if (world == null || string.IsNullOrEmpty(provinceId)) return null;
            if (!world.Provinces.TryGetValue(provinceId, out var prov)) return null;
            if (string.IsNullOrEmpty(prov.AssignedGeneralId)) return null;

            return Generals.TryGetValue(prov.AssignedGeneralId, out var gen) && gen.IsAlive ? gen : null;
        }

        public List<GeneralRuntimeState> GetGeneralsForCountry(string countryId)
        {
            EnsureInitialized();
            var list = new List<GeneralRuntimeState>();
            foreach (var g in Generals.Values)
            {
                if (g.IsAlive && g.CountryId == countryId)
                    list.Add(g);
            }
            return list;
        }

        public int GetBattlesTowardNextPromotion(string countryId)
        {
            return _battleCountSinceLastPromotion.TryGetValue(countryId, out int count) ? count : 0;
        }

        public int PromotionThreshold =>
            GameDataLoader.Instance?.NamePoolsDb?.promotion_battle_threshold > 0
                ? GameDataLoader.Instance.NamePoolsDb.promotion_battle_threshold
                : 10;

        public bool AssignGeneralToProvince(string generalId, string provinceId)
        {
            EnsureInitialized();
            var world = WorldStateManager.Instance;
            if (world == null || string.IsNullOrEmpty(generalId) || string.IsNullOrEmpty(provinceId))
                return false;

            if (!Generals.TryGetValue(generalId, out var gen) || !gen.IsAlive) return false;
            if (!world.Provinces.TryGetValue(provinceId, out var targetProv)) return false;
            if (targetProv.OwnerCountryId != gen.CountryId) return false;

            // Lepaskan jenderal dari provinsi lamanya terlebih dahulu.
            if (!string.IsNullOrEmpty(gen.AssignedProvinceId) &&
                world.Provinces.TryGetValue(gen.AssignedProvinceId, out var prevProv) &&
                prevProv.AssignedGeneralId == gen.Id)
            {
                prevProv.AssignedGeneralId = string.Empty;
            }

            // Jika provinsi tujuan sudah dijaga jenderal lain, kembalikan ke cadangan.
            if (!string.IsNullOrEmpty(targetProv.AssignedGeneralId) &&
                Generals.TryGetValue(targetProv.AssignedGeneralId, out var displaced))
            {
                displaced.AssignedProvinceId = string.Empty;
            }

            gen.AssignedProvinceId = provinceId;
            targetProv.AssignedGeneralId = gen.Id;
            OnGeneralsChanged?.Invoke();
            world.NotifyWorldChanged();
            return true;
        }

        public void UnassignGeneralFromProvince(string provinceId)
        {
            var world = WorldStateManager.Instance;
            if (world == null || !world.Provinces.TryGetValue(provinceId, out var prov)) return;
            if (string.IsNullOrEmpty(prov.AssignedGeneralId)) return;

            if (Generals.TryGetValue(prov.AssignedGeneralId, out var gen))
                gen.AssignedProvinceId = string.Empty;

            prov.AssignedGeneralId = string.Empty;
            OnGeneralsChanged?.Invoke();
        }

        public GeneralRuntimeState RecordBattleAndCheckPromotion(string countryId, string generalId, bool won, string targetProvinceId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(countryId) || countryId == "REB") return null;

            if (!string.IsNullOrEmpty(generalId) && Generals.TryGetValue(generalId, out var commander))
            {
                commander.BattlesFought++;
                if (won) commander.BattlesWon++;
            }

            int count = GetBattlesTowardNextPromotion(countryId) + 1;
            int threshold = PromotionThreshold;

            if (count < threshold)
            {
                _battleCountSinceLastPromotion[countryId] = count;
                OnGeneralsChanged?.Invoke();
                return null;
            }

            _battleCountSinceLastPromotion[countryId] = 0;
            var promoted = CreatePromotedGeneral(countryId, targetProvinceId);
            if (promoted != null)
            {
                Generals[promoted.Id] = promoted;
                OnGeneralPromoted?.Invoke(promoted);
                OnGeneralsChanged?.Invoke();
            }
            return promoted;
        }

        private GeneralRuntimeState CreatePromotedGeneral(string countryId, string assignProvinceId)
        {
            string fullName = GenerateNameFromPool(countryId);
            string[] specialties = { "Offensive", "Defensive", "Spy" };
            string spec = specialties[_rng.Next(specialties.Length)];

            int atk = spec == "Offensive" ? _rng.Next(20, 29) : _rng.Next(10, 19);
            int def = spec == "Defensive" ? _rng.Next(20, 29) : _rng.Next(10, 19);
            int spy = spec == "Spy" ? _rng.Next(20, 29) : _rng.Next(8, 17);

            string hat = PickCountryHat(countryId);
            string[] mustaches = { "trimmed", "handlebar", "walrus", "imperial" };
            string mustache = mustaches[_rng.Next(mustaches.Length)];

            string id = $"gen_proc_{countryId.ToLowerInvariant()}_{Guid.NewGuid().ToString("N").Substring(0, 6)}";
            var gen = new GeneralRuntimeState
            {
                Id = id,
                Name = fullName,
                CountryId = countryId,
                Role = "Field Officer",
                Specialty = spec,
                AttackBonus = atk,
                DefenseBonus = def,
                SpyBonus = spy,
                HatAccessory = hat,
                MustacheStyle = mustache,
                PortraitId = string.Empty,
                AssignedProvinceId = string.Empty,
                IsAlive = true,
                IsProcedural = true
            };

            var world = WorldStateManager.Instance;
            if (world != null && !string.IsNullOrEmpty(assignProvinceId) &&
                world.Provinces.TryGetValue(assignProvinceId, out var prov) &&
                prov.OwnerCountryId == countryId &&
                string.IsNullOrEmpty(prov.AssignedGeneralId))
            {
                gen.AssignedProvinceId = assignProvinceId;
                prov.AssignedGeneralId = gen.Id;
            }

            return gen;
        }

        private string GenerateNameFromPool(string countryId)
        {
            var pools = GameDataLoader.Instance?.NamePoolsDb?.country_pools;
            CountryNamePool chosenPool = null;
            if (pools != null)
            {
                foreach (var cp in pools)
                {
                    if (cp.country_id == countryId)
                    {
                        chosenPool = cp;
                        break;
                    }
                }
            }

            if (chosenPool == null || chosenPool.demographics == null || chosenPool.demographics.Count == 0)
            {
                string[] fallbackFirst = { "Arthur", "Henri", "Karl", "Victor", "Sergei", "Marco" };
                string[] fallbackLast = { "Vance", "Moreau", "Keller", "Novak", "Petrov", "Conti" };
                return $"{fallbackFirst[_rng.Next(fallbackFirst.Length)]} {fallbackLast[_rng.Next(fallbackLast.Length)]}";
            }

            float totalWeight = 0f;
            foreach (var d in chosenPool.demographics) totalWeight += Mathf.Max(0.01f, d.weight);
            double roll = _rng.NextDouble() * totalWeight;
            DemographicPool demo = chosenPool.demographics[0];
            foreach (var d in chosenPool.demographics)
            {
                roll -= Mathf.Max(0.01f, d.weight);
                if (roll <= 0d)
                {
                    demo = d;
                    break;
                }
            }

            string fn = demo.first_names.Count > 0 ? demo.first_names[_rng.Next(demo.first_names.Count)] : "Officer";
            string ln = demo.last_names.Count > 0 ? demo.last_names[_rng.Next(demo.last_names.Count)] : "Commander";
            return $"{fn} {ln}";
        }

        /// <summary>
        /// Menghasilkan pangkat Letnan sesuai bahasa negara/daerah + nama lokal prajurit pemimpin garnisun.
        /// </summary>
        public string GenerateLocalizedLieutenant(string countryId, string provinceId)
        {
            var (rankTitle, personName) = BuildLocalizedNameAndRank(countryId, provinceId);
            return $"{rankTitle} {personName}";
        }

        private (string rank, string name) BuildLocalizedNameAndRank(string countryId, string provinceId)
        {
            string pid = provinceId ?? string.Empty;

            // Cek wilayah sub-etnis historis (Finlandia, Polandia, Hungaria, Bohemia, Balkan, Levant)
            if (countryId == "RUS")
            {
                if (pid.Contains("finland"))
                    return ("Luutnantti", PickRandom(new[] { "Eero", "Väinö", "Aarne", "Mikko", "Lauri" }, new[] { "Virtanen", "Korhonen", "Mäkinen", "Laine", "Heikkinen" }));
                if (pid.Contains("warsaw") || pid.Contains("poland") || pid.Contains("lublin") || pid.Contains("lithuania"))
                    return ("Porucznik", PickRandom(new[] { "Jan", "Stanisław", "Tadeusz", "Władysław", "Józef" }, new[] { "Kowalski", "Nowak", "Zieliński", "Wiśniewski", "Kamiński" }));
                if (pid.Contains("kiev") || pid.Contains("kharkov") || pid.Contains("odessa"))
                    return ("Poruchik", PickRandom(new[] { "Pavlo", "Petro", "Mykola", "Taras", "Bohdan" }, new[] { "Kovalenko", "Bondarenko", "Shevchenko", "Melnyk", "Skoropadsky" }));
            }
            if (countryId == "AUH")
            {
                if (pid.Contains("hungary") || pid.Contains("transylvania"))
                    return ("Hadnagy", PickRandom(new[] { "István", "László", "Ferenc", "Béla", "Sándor" }, new[] { "Nagy", "Kovács", "Tóth", "Szabó", "Horváth" }));
                if (pid.Contains("bohemia") || pid.Contains("moravia"))
                    return ("Poručík", PickRandom(new[] { "Jaroslav", "František", "Václav", "Milan", "Jan" }, new[] { "Novotný", "Dvořák", "Černý", "Procházka", "Svoboda" }));
                if (pid.Contains("bosnia") || pid.Contains("croatia") || pid.Contains("dalmatia"))
                    return ("Poručnik", PickRandom(new[] { "Stjepan", "Milan", "Ante", "Nikola", "Marko" }, new[] { "Kovačević", "Babić", "Marić", "Horvat", "Petrović" }));
                if (pid.Contains("galicia"))
                    return ("Porucznik", PickRandom(new[] { "Jan", "Kazimierz", "Władysław", "Tadeusz" }, new[] { "Nowak", "Kowalski", "Kaczmarek", "Mazur" }));
            }
            if (countryId == "OTT")
            {
                if (pid.Contains("syria") || pid.Contains("palestine") || pid.Contains("mosul") || pid.Contains("baghdad") || pid.Contains("basra") || pid.Contains("hejaz") || pid.Contains("yemen"))
                    return ("Mulazim", PickRandom(new[] { "Tariq", "Faisal", "Rashid", "Zayd", "Jafar" }, new[] { "al-Hashimi", "al-Askari", "al-Azm", "al-Bakri" }));
                return ("Mülazım", PickNameFromJsonPool("OTT"));
            }

            string rank = GetLocalizedLieutenantTitle(countryId);
            if (TryGetMinorRegionalName(countryId, out string minorName))
                return (rank, minorName);

            return (rank, PickNameFromJsonPool(countryId));
        }

        private string PickNameFromJsonPool(string countryId)
        {
            return GenerateNameFromPool(countryId);
        }

        private string PickRandom(string[] firsts, string[] lasts)
        {
            return $"{firsts[_rng.Next(firsts.Length)]} {lasts[_rng.Next(lasts.Length)]}";
        }

        private bool TryGetMinorRegionalName(string countryId, out string fullName)
        {
            fullName = null;
            switch (countryId)
            {
                case "SPA":
                case "MEX":
                case "ARG":
                case "CHL":
                case "COL":
                case "VEN":
                case "PRU":
                case "BOL":
                case "CUB":
                case "ECU":
                case "PAR":
                case "URU":
                    fullName = PickRandom(
                        new[] { "Carlos", "Miguel", "Alejandro", "Javier", "Rafael", "Diego", "Mateo" },
                        new[] { "Fernández", "Gómez", "Díaz", "Morales", "Rojas", "Navarro", "Mendoza" });
                    return true;
                case "POR":
                case "BRA":
                    fullName = PickRandom(
                        new[] { "João", "Pedro", "António", "Henrique", "Lucas", "Gabriel" },
                        new[] { "Silva", "Santos", "Ferreira", "Oliveira", "Pereira", "Costa" });
                    return true;
                case "HOL":
                    fullName = PickRandom(
                        new[] { "Willem", "Hendrik", "Pieter", "Johannes", "Cornelis" },
                        new[] { "de Vries", "van Dijk", "Bakker", "Jansen", "Visser" });
                    return true;
                case "BEL":
                    fullName = PickRandom(
                        new[] { "Albert", "Henri", "Pieter", "François", "Jan" },
                        new[] { "Janssens", "Peeters", "Dubois", "Maes", "Lambert" });
                    return true;
                case "SWI":
                    fullName = PickRandom(
                        new[] { "Lukas", "Marc", "Hans", "Henri", "Reto" },
                        new[] { "Müller", "Meier", "Keller", "Rochat", "Bühler" });
                    return true;
                case "LUX":
                    fullName = PickRandom(
                        new[] { "Jean", "Pierre", "Nicolas", "Paul" },
                        new[] { "Schmit", "Weber", "Kieffer", "Muller" });
                    return true;
                case "DEN":
                case "NOR":
                    fullName = PickRandom(
                        new[] { "Henrik", "Christian", "Søren", "Olav", "Harald" },
                        new[] { "Jensen", "Nielsen", "Hansen", "Solberg", "Bakke" });
                    return true;
                case "SWE":
                    fullName = PickRandom(
                        new[] { "Erik", "Gustav", "Johan", "Anders", "Oskar" },
                        new[] { "Andersson", "Johansson", "Lindqvist", "Bergström", "Svensson" });
                    return true;
                case "SER":
                case "MNT":
                    fullName = PickRandom(
                        new[] { "Petar", "Dušan", "Nikola", "Milan", "Marko" },
                        new[] { "Petrović", "Jovanović", "Marković", "Nikolić", "Popović" });
                    return true;
                case "BUL":
                    fullName = PickRandom(
                        new[] { "Georgi", "Ivan", "Dimitar", "Nikolay", "Stefan" },
                        new[] { "Ivanov", "Georgiev", "Dimitrov", "Petrov", "Todorov" });
                    return true;
                case "ROM":
                    fullName = PickRandom(
                        new[] { "Ion", "Alexandru", "Gheorghe", "Nicolae", "Vasile" },
                        new[] { "Popescu", "Ionescu", "Popa", "Dumitru", "Stoica" });
                    return true;
                case "GRE":
                    fullName = PickRandom(
                        new[] { "Georgios", "Nikolaos", "Konstantinos", "Ioannis", "Dimitrios" },
                        new[] { "Papadopoulos", "Vasileiou", "Nikolaidis", "Karamanlis", "Pappas" });
                    return true;
                case "ALB":
                    fullName = PickRandom(
                        new[] { "Ahmet", "Gjergj", "Ismail", "Bajram", "Lekë" },
                        new[] { "Hoxha", "Krasniqi", "Gashi", "Berisha", "Leka" });
                    return true;
                case "PER":
                    fullName = PickRandom(
                        new[] { "Reza", "Ali", "Mohammad", "Hossein", "Dariush" },
                        new[] { "Ahmadi", "Hosseini", "Karimi", "Shirazi", "Tehrani" });
                    return true;
                case "SAU":
                    fullName = PickRandom(
                        new[] { "Faisal", "Abdulaziz", "Khalid", "Salman", "Tariq" },
                        new[] { "al-Saud", "al-Rashid", "al-Harbi", "al-Dosari" });
                    return true;
                case "AFG":
                    fullName = PickRandom(
                        new[] { "Amanullah", "Habibullah", "Nadir", "Sher", "Ahmad" },
                        new[] { "Barakzai", "Durrani", "Ghilzai", "Wardak" });
                    return true;
                case "ETH":
                    fullName = PickRandom(
                        new[] { "Tafari", "Abebe", "Bekele", "Tadesse", "Girma" },
                        new[] { "Mekonnen", "Wolde", "Tesfaye", "Haile", "Gebre" });
                    return true;
                case "RAJ":
                    fullName = PickRandom(
                        new[] { "Rajendra", "Vikram", "Arjun", "Harpreet", "Pratap" },
                        new[] { "Singh", "Rathore", "Sharma", "Patel", "Verma" });
                    return true;
                case "SIA":
                    fullName = PickRandom(
                        new[] { "Somchai", "Prasert", "Narong", "Kittisak", "Chai" },
                        new[] { "Bunnag", "Sukhum", "Sirisena", "Rattanakosin" });
                    return true;
                case "MON":
                    fullName = PickRandom(
                        new[] { "Damdin", "Batu", "Choidorj", "Sukh", "Temür" },
                        new[] { "Sükhbaatar", "Choibalsan", "Dorj", "Bataar" });
                    return true;
                case "CAN":
                case "AST":
                case "NZL":
                case "SAF":
                case "LIB":
                    fullName = PickRandom(
                        new[] { "Arthur", "John", "William", "Thomas", "Henry", "James" },
                        new[] { "Currie", "Monash", "Freyberg", "Botha", "MacDonald", "Roberts" });
                    return true;
                case "REB":
                    fullName = PickRandom(
                        new[] { "Mikhail", "Tariq", "Mateo", "Jan", "Kaelen" },
                        new[] { "Kralj", "al-Fayed", "Morel", "Kovac", "Reyes" });
                    return true;
                default:
                    return false;
            }
        }

        public static string GetLocalizedLieutenantTitle(string countryId)
        {
            return countryId switch
            {
                "GER" => "Leutnant",
                "AUH" => "Leutnant",
                "SWI" => "Leutnant",
                "OTT" => "Mülazım",
                "FRA" or "BEL" or "LUX" => "Lieutenant",
                "ENG" or "CAN" or "AST" or "NZL" or "SAF" or "RAJ" or "USA" or "LIB" => "Lieutenant",
                "RUS" or "BUL" => "Poruchik",
                "SER" or "MNT" => "Poručnik",
                "ITA" => "Tenente",
                "POR" or "BRA" => "Tenente",
                "SPA" or "MEX" or "ARG" or "CHL" or "COL" or "VEN" or "PRU" or "BOL" or "CUB" or "ECU" or "PAR" or "URU" => "Teniente",
                "HOL" => "Luitenant",
                "SWE" => "Löjtnant",
                "DEN" => "Løjtnant",
                "NOR" => "Løytnant",
                "ROM" => "Locotenent",
                "GRE" => "Ypolochagos",
                "ALB" => "Toger",
                "PER" => "Setvan",
                "SAU" or "AFG" => "Mulazim",
                "ETH" => "Meto Aleqa",
                "JAP" => "Chūi",
                "CHI" => "Zhōngwèi",
                "MON" => "Deslegch",
                "SIA" => "Roi Tho",
                "REB" => "Insurgent Lt.",
                _ => "Lieutenant"
            };
        }

        public static string PickCountryHat(string countryId)
        {
            return countryId switch
            {
                "GER" => "pickelhaube",
                "FRA" => "kepi",
                "OTT" => "fez",
                "ENG" or "CAN" or "AST" or "RAJ" or "SAF" or "NZL" => "pith_helmet",
                "RUS" or "BUL" or "SER" => "kalpak",
                "SAU" or "PER" => "turban_keffiyeh",
                _ => "peaked_cap"
            };
        }
    }
}
