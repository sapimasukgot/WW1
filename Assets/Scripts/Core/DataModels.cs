using System;
using System.Collections.Generic;

namespace WW1GrandStrategy.Core
{
    // =========================================================================
    // DATA MODELS (SERIALIZABLE DTOs)
    // Seluruh kelas di file ini memakai [Serializable] agar bisa dibaca langsung
    // oleh UnityEngine.JsonUtility dan mudah dimodifikasi lewat folder Mods/.
    // =========================================================================

    [Serializable]
    public class CountriesDatabase
    {
        public string schema_version;
        public string start_date;
        public List<CountryData> countries = new();
        public List<WarPairData> initial_wars = new();
        public List<AlliancePairWrapper> initial_alliances = new();
    }

    [Serializable]
    public class CountryData
    {
        public string id;
        public string name;
        public string short_name;
        public string government;
        public string faction;
        public string flag_key;
        public string map_color_hex;
        public string capital_province_id;
        public int starting_treasury;
        public int starting_manpower;
        public List<string> starting_techs = new();
        public string puppet_master_id;
        public bool is_playable;
        public string ai_personality;
    }

    [Serializable]
    public class WarPairData
    {
        public string attacker_id;
        public string defender_id;
        public string start_date;
    }

    [Serializable]
    public class AlliancePairWrapper
    {
        // Catatan: JsonUtility tidak membaca array-of-arrays mentah,
        // sehingga saat perlu atau lewat Mod loader, struktur ini siap dipakai.
        public string country_a;
        public string country_b;
    }

    [Serializable]
    public class ProvincesDatabase
    {
        public string schema_version;
        public int map_width;
        public int map_height;
        public int total_provinces;
        public List<ProvinceData> provinces = new();
        public List<SeaLaneData> sea_lanes = new();
    }

    [Serializable]
    public class ProvinceData
    {
        public string id;
        public string name;
        public string continent;
        public string owner_id;
        public string terrain;
        public int economy;
        public int manpower;
        public int starting_garrison;
        public bool is_coastal;
        public bool is_capital;
        public int[] rgb_color;
        public int[] center_px;
        public List<string> adjacent_provinces = new();
        public List<string> sea_adjacent_provinces = new();
    }

    [Serializable]
    public class SeaLaneData
    {
        public string id;
        public string from_province_id;
        public string to_province_id;
        public string name;
    }

    [Serializable]
    public class GeneralsDatabase
    {
        public string schema_version;
        public List<GeneralData> generals = new();
    }

    [Serializable]
    public class GeneralData
    {
        public string id;
        public string name;
        public string country_id;
        public string role;
        public string specialty;
        public int attack_bonus;
        public int defense_bonus;
        public int spy_bonus;
        public int age_1914;
        public string hat_accessory;
        public string mustache_style;
        public string portrait_id;
        public string starting_province_id;
    }

    [Serializable]
    public class NamePoolsDatabase
    {
        public string schema_version;
        public int promotion_battle_threshold;
        public List<CountryNamePool> country_pools = new();
    }

    [Serializable]
    public class CountryNamePool
    {
        public string country_id;
        public List<DemographicPool> demographics = new();
    }

    [Serializable]
    public class DemographicPool
    {
        public string culture;
        public float weight;
        public List<string> first_names = new();
        public List<string> last_names = new();
    }

    [Serializable]
    public class TechTreeDatabase
    {
        public string schema_version;
        public List<TechData> technologies = new();
    }

    [Serializable]
    public class TechData
    {
        public string id;
        public string name;
        public string category;
        public int tier;
        public int cost_money;
        public int research_turns;
        public List<string> prerequisites = new();
        public string unlocks_unit;
        public TechEffects effects;
    }

    [Serializable]
    public class TechEffects
    {
        public int infantry_attack_pct;
        public int cavalry_speed_pct;
        public int artillery_attack_pct;
        public int defense_bonus_pct;
        public int supply_range_bonus;
        public int public_order_bonus;
        public int naval_strength_pct;
        public int blockade_efficiency_pct;
        public int casualty_reduction_pct;
        public int offensive_breakthrough_pct;
        public int enemy_morale_penalty;
        public int spy_bonus_pct;
        public int brute_force_upset_bonus_pct;
        public int trench_ignore_pct;
    }

    [Serializable]
    public class FormablesDatabase
    {
        public string schema_version;
        public List<FormableNationData> formables = new();
    }

    [Serializable]
    public class FormableNationData
    {
        public string id;
        public string source_country_id;
        public string new_name;
        public string new_flag_key;
        public string new_map_color_hex;
        public List<string> required_province_ids = new();
        public int bonus_manpower;
        public int bonus_public_order;
    }

    [Serializable]
    public class CombatConfigDatabase
    {
        public string schema_version;
        public TacticalClashConfig tactical_clash;
        public PublicOrderConfig public_order;
        public DiplomacyConfig diplomacy;
        public AssassinationQteConfig assassination_qte;
    }

    [Serializable]
    public class TacticalClashConfig
    {
        public int max_rounds;
        public int points_to_win;
        public bool allow_early_annihilation_win;
        public GambleUpsetConfig gamble_upset;
        public CasualtiesConfig casualties;
        public StrategicAiConfig strategic_ai;
    }

    [Serializable]
    public class GambleUpsetConfig
    {
        public float brute_force_troop_ratio;
        public string brute_force_tank_tech_id;
        public float brute_force_base_chance;
        public float brute_force_pyrrhic_casualty_multiplier;
        public float general_aura_upset_chance;
    }

    [Serializable]
    public class CasualtiesConfig
    {
        public float winner_base_loss_rate;
        public float loser_base_loss_rate;
        public float draw_base_loss_rate;
        public int minimum_casualties_per_round;
    }

    [Serializable]
    public class StrategicAiConfig
    {
        public float base_weight;
        public float pattern_counter_weight;
        public float ratio_advantage_offensive_weight;
        public float ratio_disadvantage_defensive_weight;
        public float general_specialty_weight;
    }

    [Serializable]
    public class PublicOrderConfig
    {
        public int min_value;
        public int max_value;
        public int riot_threshold;
        public int supply_blockade_penalty_per_turn;
        public int war_weariness_penalty_per_turn;
        public int conquest_instability_penalty;
        public int garrison_bonus_per_1000_troops;
        public int supply_intact_bonus_per_turn;
    }

    [Serializable]
    public class DiplomacyConfig
    {
        public int min_relation;
        public int max_relation;
        public List<string> reliability_levels = new();
        public int betrayal_reliability_drop;
    }

    [Serializable]
    public class AssassinationQteConfig
    {
        public int total_prompts;
        public float seconds_per_prompt;
        public int early_death_max_prompt_index;
        public int target_public_order_penalty_on_success;
        public int scandal_reliability_penalty_on_death;
    }
}
