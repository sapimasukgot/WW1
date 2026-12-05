using System.Collections.Generic;
using UnityEngine;

namespace WW1GrandStrategy.Simulation
{
    public class NationalCapitalBuff
    {
        public string CountryId;
        public string CapitalProvinceId;
        public string Title;
        public string Description;
        public int CaptureGoldBounty;
        public int CaptureManpowerBounty;
        public int MonthlyGoldBonus;
        public int MonthlyManpowerBonus;
        public int ResearchTurnReduction;
        public float CombatPowerBonusPct;
    }

    public struct AggregatedNationalBuffs
    {
        public int MonthlyGold;
        public int MonthlyManpower;
        public int ResearchTurnReduction;
        public float CombatPowerBonusPct;
        public int ControlledCapitalsCount;
    }

    public static class NationalBuffDatabase
    {
        private static Dictionary<string, NationalCapitalBuff> _byCapital;
        private static Dictionary<string, NationalCapitalBuff> _byCountry;

        private static void EnsureBuilt()
        {
            if (_byCapital != null) return;
            _byCapital = new Dictionary<string, NationalCapitalBuff>();
            _byCountry = new Dictionary<string, NationalCapitalBuff>();

            void Add(string cid, string capId, string title, string desc,
                int capGold = 0, int capMp = 0, int moGold = 0, int moMp = 0, int resRed = 0, float combatPct = 0f)
            {
                var b = new NationalCapitalBuff
                {
                    CountryId = cid,
                    CapitalProvinceId = capId,
                    Title = title,
                    Description = desc,
                    CaptureGoldBounty = capGold,
                    CaptureManpowerBounty = capMp,
                    MonthlyGoldBonus = moGold,
                    MonthlyManpowerBonus = moMp,
                    ResearchTurnReduction = resRed,
                    CombatPowerBonusPct = combatPct
                };
                _byCapital[capId] = b;
                _byCountry[cid] = b;
            }

            Add("GER", "brandenburg", "Krupp & Prussian Science", "-1 Research Turn, +10% Combat, +200g bounty",
                capGold: 200, moGold: 30, resRed: 1, combatPct: 0.10f);
            Add("SWI", "switzerland", "Swiss Banking Vaults", "+400g capture bounty, +65g/mo",
                capGold: 400, moGold: 65);
            Add("ENG", "london", "City of London Finance", "+350g capture bounty, +60g/mo",
                capGold: 350, moGold: 60);
            Add("FRA", "ile_de_france", "French 75mm & Élan", "+12% Combat Power, +35g/mo",
                capGold: 220, moGold: 35, combatPct: 0.12f);
            Add("RUS", "st_petersburg", "Russian Steamroller", "+2,500 Manpower/mo, +4,000 MP bounty",
                capMp: 4000, moMp: 2500);
            Add("AUH", "lower_austria", "Danubian Metallurgy", "+40g/mo, +800 Manpower/mo",
                capGold: 180, moGold: 40, moMp: 800);
            Add("OTT", "constantinople", "Bosphorus Straits Toll", "+45g/mo, +1,000 Manpower/mo",
                capGold: 160, moGold: 45, moMp: 1000);
            Add("ITA", "lazio", "Alpine Industrial Corps", "+8% Combat Power, +30g/mo",
                capGold: 150, moGold: 30, combatPct: 0.08f);
            Add("BEL", "flanders_brabant", "Flanders Heavy Industry", "+220g capture bounty, +45g/mo",
                capGold: 220, moGold: 45);
            Add("HOL", "holland", "Dutch Maritime Trade", "+260g capture bounty, +55g/mo",
                capGold: 260, moGold: 55);
            Add("SWE", "svealand", "Kiruna Iron Ore", "+35g/mo, +8% Combat Power",
                capGold: 150, moGold: 35, combatPct: 0.08f);
            Add("NOR", "christiania", "North Sea Shipping", "+140g bounty, +35g/mo",
                capGold: 140, moGold: 35);
            Add("DEN", "zealand", "Baltic Sound Toll", "+140g bounty, +35g/mo",
                capGold: 140, moGold: 35);
            Add("SPA", "castile", "Iberian Reserves", "+30g/mo, +1,000 Manpower/mo",
                capGold: 140, moGold: 30, moMp: 1000);
            Add("POR", "lisbon", "Atlantic Ports", "+120g bounty, +30g/mo",
                capGold: 120, moGold: 30);
            Add("ROM", "wallachia", "Ploiești Oil Fields", "+240g capture bounty, +50g/mo",
                capGold: 240, moGold: 50);
            Add("SER", "belgrade", "Balkan Resilience", "+10% Combat Power, +600 Manpower/mo",
                moMp: 600, combatPct: 0.10f);
            Add("BUL", "sofia", "Prussia of the Balkans", "+10% Combat Power, +500 Manpower/mo",
                moMp: 500, combatPct: 0.10f);
            Add("GRE", "attica", "Aegean Merchant Fleet", "+130g bounty, +30g/mo",
                capGold: 130, moGold: 30);
            Add("LUX", "luxembourg", "ARBED Steelworks", "+160g capture bounty, +30g/mo",
                capGold: 160, moGold: 30);
            Add("MNT", "montenegro", "Mountain Stronghold", "+6% Combat Power",
                combatPct: 0.06f);
            Add("ALB", "albania", "Adriatic Foothold", "+20g/mo",
                moGold: 20);

            Add("USA", "mid_atlantic", "American Industrial Giant", "+450g bounty, +75g/mo, -1 Research Turn",
                capGold: 450, moGold: 75, resRed: 1);
            Add("JAP", "kanto", "Meiji Modernization", "-1 Research Turn, +10% Combat Power",
                capGold: 200, resRed: 1, combatPct: 0.10f);
            Add("CHI", "zhili", "Vast Imperial Manpower", "+3,500 Manpower/mo, +5,000 MP bounty",
                capMp: 5000, moMp: 3500);
            Add("RAJ", "delhi", "Indian Subcontinent Levy", "+3,000 Manpower/mo, +40g/mo",
                capGold: 180, moGold: 40, moMp: 3000);
            Add("CAN", "ontario", "Trans-Atlantic Grain & Timber", "+35g/mo, +900 Manpower/mo",
                capGold: 150, moGold: 35, moMp: 900);
            Add("AST", "new_south_wales", "ANZAC Corps & Wool", "+30g/mo, +7% Combat Power",
                capGold: 140, moGold: 30, combatPct: 0.07f);
            Add("NZL", "north_island", "Pacific Supply Depot", "+25g/mo, +5% Combat Power",
                moGold: 25, combatPct: 0.05f);
            Add("SAF", "cape_colony", "Witwatersrand Gold Mines", "+300g capture bounty, +55g/mo",
                capGold: 300, moGold: 55);
            Add("PER", "tehran", "Anglo-Persian Oil Fields", "+220g capture bounty, +45g/mo",
                capGold: 220, moGold: 45);
            Add("SAU", "nejd", "Arabian Desert Mobility", "+6% Combat Power, +25g/mo",
                moGold: 25, combatPct: 0.06f);
            Add("AFG", "kabul", "Hindu Kush Defenses", "+8% Combat Power",
                combatPct: 0.08f);
            Add("SIA", "bangkok", "Chao Phraya Rice Bowl", "+25g/mo, +700 Manpower/mo",
                moGold: 25, moMp: 700);
            Add("MON", "urga", "Steppe Horsemen", "+7% Combat Power, +500 Manpower/mo",
                moMp: 500, combatPct: 0.07f);
            Add("ETH", "addis_ababa", "Adwa Victory Spirit", "+9% Combat Power, +700 Manpower/mo",
                moMp: 700, combatPct: 0.09f);
            Add("LIB", "liberia", "West African Rubber", "+25g/mo",
                moGold: 25);
            Add("MEX", "mexico_city", "Tampico Oil & Silver", "+200g bounty, +40g/mo",
                capGold: 200, moGold: 40);
            Add("BRA", "rio_de_janeiro", "Amazon Rubber & Coffee", "+180g bounty, +40g/mo, +800 MP/mo",
                capGold: 180, moGold: 40, moMp: 800);
            Add("ARG", "buenos_aires", "Pampas Beef & Grain", "+200g bounty, +45g/mo",
                capGold: 200, moGold: 45);
            Add("CHL", "santiago", "Atacama Nitrate (Munitions)", "+160g bounty, +35g/mo, +6% Combat",
                capGold: 160, moGold: 35, combatPct: 0.06f);
            Add("VEN", "caracas", "Maracaibo Oil Reserves", "+160g bounty, +35g/mo",
                capGold: 160, moGold: 35);
            Add("COL", "bogota", "Andean Coffee Trade", "+30g/mo", moGold: 30);
            Add("PRU", "lima", "Andean Copper Mines", "+30g/mo", moGold: 30);
            Add("BOL", "la_paz", "Potosí Tin & Silver", "+35g/mo", moGold: 35);
            Add("CUB", "cuba", "Caribbean Sugar Trade", "+150g bounty, +35g/mo", capGold: 150, moGold: 35);
            Add("ECU", "quito", "Guayaquil Cacao Trade", "+25g/mo", moGold: 25);
            Add("PAR", "paraguay", "Chaco Timber", "+20g/mo, +400 MP/mo", moGold: 20, moMp: 400);
            Add("URU", "uruguay", "Montevideo Port", "+25g/mo", moGold: 25);
        }

        public static NationalCapitalBuff GetByCapitalProvince(string provinceId)
        {
            if (string.IsNullOrEmpty(provinceId)) return null;
            EnsureBuilt();
            return _byCapital.TryGetValue(provinceId, out var b) ? b : null;
        }

        public static NationalCapitalBuff GetByCountryId(string countryId)
        {
            if (string.IsNullOrEmpty(countryId)) return null;
            EnsureBuilt();
            return _byCountry.TryGetValue(countryId, out var b) ? b : null;
        }

        public static AggregatedNationalBuffs EvaluateCountryBuffs(string countryId, WorldStateManager world)
        {
            EnsureBuilt();
            var agg = new AggregatedNationalBuffs();
            if (world == null || string.IsNullOrEmpty(countryId)) return agg;

            foreach (var kv in _byCapital)
            {
                if (world.Provinces.TryGetValue(kv.Key, out var p) && p.OwnerCountryId == countryId)
                {
                    var b = kv.Value;
                    agg.MonthlyGold += b.MonthlyGoldBonus;
                    agg.MonthlyManpower += b.MonthlyManpowerBonus;
                    agg.ResearchTurnReduction += b.ResearchTurnReduction;
                    agg.CombatPowerBonusPct += b.CombatPowerBonusPct;
                    agg.ControlledCapitalsCount++;
                }
            }

            agg.CombatPowerBonusPct = Mathf.Min(agg.CombatPowerBonusPct, 0.45f);
            agg.ResearchTurnReduction = Mathf.Min(agg.ResearchTurnReduction, 2);
            return agg;
        }
    }
}
