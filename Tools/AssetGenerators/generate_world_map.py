"""
Procedural 1914 Historical World Map Generator (CC0 / Public Domain)
Menggunakan Natural Earth 50m admin_0 + 10m admin_1 (100% Public Domain) untuk
membangun masker batas negara era Juli 1914 yang persis dengan peta dunia nyata
(Alsace-Lorraine, Prusia Timur/Barat, Posen, Silesia, Polandia Kongres, Galicia,
Transylvania, Tyrol Selatan, Bosnia, Hejaz, Korea, Taiwan, koloni Afrika/Asia),
lalu membagi tiap kekaisaran menjadi 290+ provinsi historis 1914.

Output:
  - Assets/Art/Map/ProvinceMap.png   (4096x2048, lossless RGB lookup, no anti-aliasing)
  - Assets/Art/Map/VisualMap.png     (4096x2048, Vintage Military Paper style)
  - Assets/StreamingAssets/Data/provinces.json
"""

import json
import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW_GEO = os.path.join(os.path.dirname(__file__), "raw_geo")
GEO_ADMIN0 = os.path.join(RAW_GEO, "ne_50m_admin_0_countries.geojson")
GEO_ADMIN1 = os.path.join(RAW_GEO, "ne_10m_admin_1_states_provinces.geojson")
GEO_LAKES = os.path.join(RAW_GEO, "ne_50m_lakes.geojson")

OUT_PROVINCE_MAP = os.path.join(ROOT_DIR, "Assets", "Art", "Map", "ProvinceMap.png")
OUT_VISUAL_MAP = os.path.join(ROOT_DIR, "Assets", "Art", "Map", "VisualMap.png")
OUT_PROVINCES_JSON = os.path.join(ROOT_DIR, "Assets", "StreamingAssets", "Data", "provinces.json")

MAP_W = 4096
MAP_H = 2048

LAT_MIN = -57.0
LAT_MAX = 73.0
LON_MIN = -180.0
LON_MAX = 180.0


def lonlat_to_px(lon, lat):
    x = (lon - LON_MIN) / (LON_MAX - LON_MIN) * (MAP_W - 1)
    y = (LAT_MAX - lat) / (LAT_MAX - LAT_MIN) * (MAP_H - 1)
    return float(x), float(y)


def province_tuple(pid, name, continent, owner, terrain, econ, manpower, lat, lon,
                   coastal=True, capital=False, sub_seeds=None):
    return {
        "id": pid,
        "name": name,
        "continent": continent,
        "owner_id": owner,
        "terrain": terrain,
        "economy": econ,
        "manpower": manpower,
        "starting_garrison": max(400, int(manpower * 0.25)),
        "is_coastal": coastal,
        "is_capital": capital,
        "lat": lat,
        "lon": lon,
        "sub_seeds": sub_seeds or []
    }


def build_1914_provinces():
    P = []
    add = lambda *args, **kwargs: P.append(province_tuple(*args, **kwargs))

    # ==================== EUROPE: GERMAN EMPIRE (14) ====================
    add("brandenburg", "Brandenburg-Berlin", "Europe", "GER", "Plains", 48, 4500, 52.5, 13.4, False, True, [(52.1, 12.6), (52.7, 14.2)])
    add("east_prussia", "East Prussia", "Europe", "GER", "Forest", 26, 2800, 54.4, 21.0, True, False, [(53.8, 20.5), (55.2, 21.5)])
    add("west_prussia", "West Prussia", "Europe", "GER", "Plains", 24, 2400, 54.0, 18.2, True, False, [(53.4, 18.0)])
    add("posen", "Posen", "Europe", "GER", "Plains", 24, 2600, 52.4, 16.9, False, False, [(51.9, 17.3), (52.9, 16.6)])
    add("silesia", "Silesia", "Europe", "GER", "Hills", 36, 3600, 51.1, 17.0, False, False, [(50.3, 18.4), (51.5, 15.8)])
    add("pomerania", "Pomerania", "Europe", "GER", "Plains", 22, 2200, 53.7, 15.4, True, False, [(54.1, 16.5)])
    add("mecklenburg", "Mecklenburg", "Europe", "GER", "Plains", 18, 1700, 53.8, 12.1, True, False)
    add("schleswig_holstein", "Schleswig-Holstein", "Europe", "GER", "Plains", 24, 2100, 54.6, 9.5, True, False, [(55.1, 9.2), (53.8, 10.0)])
    add("hanover", "Hanover", "Europe", "GER", "Plains", 30, 3000, 52.6, 9.5, True, False, [(53.1, 8.2)])
    add("rhineland", "Rhineland-Westphalia", "Europe", "GER", "Hills", 52, 4600, 51.2, 7.1, False, False, [(50.4, 7.2), (51.7, 7.8)])
    add("saxony", "Kingdom of Saxony", "Europe", "GER", "Hills", 36, 3200, 51.0, 13.4, False, False, [(50.8, 11.4)])
    add("bavaria", "Bavaria", "Europe", "GER", "Hills", 38, 3600, 48.8, 11.5, False, False, [(49.6, 11.0), (47.9, 11.8)])
    add("wurttemberg", "Württemberg-Baden", "Europe", "GER", "Forest", 30, 2800, 48.8, 9.0, False, False, [(49.7, 8.6)])
    add("alsace_lorraine", "Alsace-Lorraine", "Europe", "GER", "Hills", 34, 3000, 48.6, 7.2, False, False, [(49.1, 6.4), (47.8, 7.2)])

    # ==================== EUROPE: AUSTRIA-HUNGARY (12) ====================
    add("lower_austria", "Lower Austria & Vienna", "Europe", "AUH", "Hills", 42, 3600, 48.2, 16.0, False, True, [(47.5, 14.5)])
    add("tyrol", "Tyrol & Vorarlberg", "Europe", "AUH", "Mountains", 20, 1800, 47.0, 11.4, False, False, [(46.3, 11.3)])
    add("bohemia", "Bohemia", "Europe", "AUH", "Hills", 38, 3400, 50.0, 14.4, False, False, [(49.3, 14.0), (50.5, 14.0)])
    add("moravia", "Moravia", "Europe", "AUH", "Hills", 28, 2500, 49.4, 16.9, False, False, [(49.8, 18.0)])
    add("galicia", "West Galicia", "Europe", "AUH", "Plains", 24, 2800, 50.0, 20.6, False, False, [(49.8, 21.8)])
    add("east_galicia", "East Galicia & Bukovina", "Europe", "AUH", "Hills", 24, 3000, 49.4, 24.4, False, False, [(48.3, 25.5)])
    add("slovakia", "Upper Hungary (Slovakia)", "Europe", "AUH", "Mountains", 20, 2400, 48.7, 19.3, False, False, [(48.8, 21.3)])
    add("hungary", "Central Hungary", "Europe", "AUH", "Plains", 34, 3400, 47.3, 19.2, False, False, [(46.7, 17.6), (47.5, 21.0)])
    add("transylvania", "Transylvania", "Europe", "AUH", "Mountains", 24, 2600, 46.5, 24.2, False, False, [(45.8, 22.8), (47.2, 23.8)])
    add("croatia_slavonia", "Croatia-Slavonia", "Europe", "AUH", "Plains", 20, 2200, 45.7, 16.4, False, False, [(45.5, 18.5)])
    add("dalmatia", "Dalmatia & Istria", "Europe", "AUH", "Hills", 18, 1600, 44.3, 15.6, True, False, [(45.5, 14.0), (43.2, 16.9)])
    add("bosnia", "Bosnia-Herzegovina", "Europe", "AUH", "Mountains", 18, 2000, 44.0, 17.8, False, False, [(43.4, 18.0)])

    # ==================== EUROPE: RUSSIAN EMPIRE (22) ====================
    add("st_petersburg", "Ingria (St. Petersburg)", "Europe", "RUS", "Forest", 44, 4000, 59.8, 30.3, True, True, [(59.3, 28.8)])
    add("finland", "Grand Duchy of Finland", "Europe", "RUS", "Forest", 24, 2200, 61.5, 25.0, True, False, [(60.4, 22.8), (62.8, 28.0)])
    add("lapland", "Oulu & Lapland", "Europe", "RUS", "Tundra", 12, 1000, 66.5, 26.5, True, False, [(64.8, 26.0), (68.5, 27.5)])
    add("karelia", "Karelia & Olonets", "Europe", "RUS", "Forest", 14, 1200, 63.0, 34.0, True, False, [(61.8, 34.5)])
    add("estonia_livonia", "Estonia & Livonia", "Europe", "RUS", "Plains", 24, 2000, 58.3, 25.5, True, False, [(59.2, 25.0), (57.3, 25.5)])
    add("courland", "Courland", "Europe", "RUS", "Plains", 18, 1500, 56.8, 22.8, True, False, [(56.5, 21.8)])
    add("vilna", "Vilna & Kovno", "Europe", "RUS", "Forest", 22, 2200, 54.9, 24.8, False, False, [(55.6, 23.2), (53.8, 23.9)])
    add("warsaw", "Congress Poland (Warsaw)", "Europe", "RUS", "Plains", 34, 3600, 52.3, 20.8, False, False, [(52.9, 22.8), (51.8, 19.6)])
    add("lublin", "Congress Poland (Lublin)", "Europe", "RUS", "Plains", 24, 2600, 51.1, 22.5, False, False, [(50.9, 20.8)])
    add("minsk", "Minsk & White Ruthenia", "Europe", "RUS", "Forest", 24, 2800, 53.7, 27.8, False, False, [(52.5, 26.0), (54.8, 29.8)])
    add("smolensk", "Smolensk & Tver", "Europe", "RUS", "Forest", 24, 2800, 55.3, 33.5, False, False, [(56.7, 35.5)])
    add("moscow", "Moscow", "Europe", "RUS", "Plains", 46, 4800, 55.7, 37.6, False, False, [(54.5, 38.5), (56.8, 39.5)])
    add("novgorod", "Novgorod & Pskov", "Europe", "RUS", "Forest", 20, 2200, 58.0, 31.8, False, False, [(57.5, 28.8)])
    add("arkhangelsk", "Arkhangelsk & Kola", "Europe", "RUS", "Tundra", 12, 1100, 65.5, 42.0, True, False, [(67.8, 35.5), (65.0, 52.0)])
    add("volga_nizhny", "Nizhny Novgorod & Kazan", "Europe", "RUS", "Plains", 28, 3400, 56.2, 46.5, False, False, [(58.0, 46.0)])
    add("samara", "Samara & Saratov", "Europe", "RUS", "Plains", 26, 3200, 52.2, 48.0, False, False, [(51.0, 45.0)])
    add("kiev", "Kiev", "Europe", "RUS", "Plains", 34, 3800, 50.4, 30.6, False, False, [(49.2, 31.5), (51.3, 31.5)])
    add("podolia", "Volhynia & Podolia", "Europe", "RUS", "Plains", 24, 2800, 49.8, 27.2, False, False, [(51.0, 26.5), (48.7, 28.2)])
    add("kharkov", "Kharkov & Ekaterinoslav", "Europe", "RUS", "Plains", 30, 3400, 49.2, 36.2, False, False, [(48.3, 35.0)])
    add("odessa", "Kherson & Odessa", "Europe", "RUS", "Plains", 28, 2800, 47.0, 29.5, True, False, [(47.0, 32.5)])
    add("crimea", "Taurida (Crimea)", "Europe", "RUS", "Hills", 22, 1800, 45.2, 34.2, True, False, [(46.2, 35.5)])
    add("don_kuban", "Don & Kuban Host", "Europe", "RUS", "Plains", 28, 3200, 47.0, 41.0, True, False, [(45.2, 39.5), (48.5, 44.0)])

    # ==================== EUROPE: FRANCE (10) ====================
    add("ile_de_france", "Île-de-France", "Europe", "FRA", "Plains", 50, 4400, 48.8, 2.3, False, True, [(48.0, 1.8)])
    add("picardy", "Picardy & Nord", "Europe", "FRA", "Plains", 36, 3200, 50.2, 2.7, True, False, [(50.7, 2.2)])
    add("normandy", "Normandy", "Europe", "FRA", "Plains", 30, 2600, 49.1, -0.4, True, False, [(49.5, 0.8)])
    add("brittany", "Brittany & Maine", "Europe", "FRA", "Hills", 26, 2500, 48.1, -2.8, True, False, [(47.4, -1.6)])
    add("champagne", "Champagne", "Europe", "FRA", "Plains", 30, 2600, 49.0, 4.3, False, False, [(48.3, 3.8)])
    add("lorraine", "French Lorraine", "Europe", "FRA", "Hills", 28, 2400, 48.7, 5.7, False, False, [(49.3, 5.4)])
    add("burgundy", "Burgundy & Lyon", "Europe", "FRA", "Hills", 32, 2800, 46.5, 4.7, False, False, [(47.4, 5.2), (45.8, 5.8)])
    add("aquitaine", "Aquitaine & Gascony", "Europe", "FRA", "Plains", 28, 2500, 44.8, -0.4, True, False, [(43.6, -0.8), (46.0, 0.5)])
    add("languedoc", "Languedoc & Auvergne", "Europe", "FRA", "Hills", 26, 2400, 44.2, 2.5, True, False, [(45.6, 3.0)])
    add("provence", "Provence & Corsica", "Europe", "FRA", "Mountains", 30, 2600, 43.7, 6.0, True, False, [(42.2, 9.1)])

    # ==================== EUROPE: BRITISH EMPIRE (6) ====================
    add("london", "Home Counties & London", "Europe", "ENG", "Plains", 56, 4600, 51.5, -0.1, True, True, [(51.2, 1.0)])
    add("wessex", "Southwest England & Wales", "Europe", "ENG", "Hills", 32, 2800, 51.5, -3.2, True, False, [(50.6, -3.8), (52.7, -3.6)])
    add("midlands", "Midlands & Yorkshire", "Europe", "ENG", "Plains", 42, 3800, 53.4, -1.6, True, False, [(52.5, -1.5)])
    add("northumbria", "Northern England", "Europe", "ENG", "Hills", 26, 2200, 54.9, -2.0, True, False)
    add("scotland", "Scotland", "Europe", "ENG", "Mountains", 28, 2400, 56.6, -4.0, True, False, [(55.9, -3.4), (57.6, -4.5)])
    add("ireland", "Ireland", "Europe", "ENG", "Plains", 28, 2800, 53.3, -7.8, True, False, [(54.6, -6.2), (52.1, -8.5)])

    # ==================== EUROPE: ITALY (7) ====================
    add("piedmont", "Piedmont & Liguria", "Europe", "ITA", "Mountains", 32, 2600, 44.9, 7.8, True, False, [(44.4, 8.9)])
    add("lombardy", "Lombardy", "Europe", "ITA", "Plains", 36, 3000, 45.6, 9.5, False, False)
    add("venetia", "Venetia", "Europe", "ITA", "Plains", 28, 2500, 45.6, 12.0, True, False)
    add("tuscany", "Tuscany & Emilia", "Europe", "ITA", "Hills", 28, 2500, 44.1, 11.2, True, False)
    add("lazio", "Lazio & Umbria", "Europe", "ITA", "Hills", 34, 2800, 42.1, 12.6, True, True)
    add("campania", "Campania & Calabria", "Europe", "ITA", "Hills", 26, 2800, 40.6, 15.2, True, False, [(39.1, 16.5), (41.1, 16.8)])
    add("sicily", "Sicily & Sardinia", "Europe", "ITA", "Hills", 24, 2400, 37.6, 14.0, True, False, [(40.0, 9.0)])

    # ==================== EUROPE: IBERIA, LOW COUNTRIES, ALPS (11) ====================
    add("castile", "Castile & Madrid", "Europe", "SPA", "Hills", 32, 3000, 40.4, -3.7, False, True, [(41.6, -4.5)])
    add("catalonia", "Catalonia & Aragon", "Europe", "SPA", "Hills", 30, 2500, 41.4, 1.2, True, False, [(39.6, -0.4)])
    add("andalusia", "Andalusia", "Europe", "SPA", "Hills", 26, 2400, 37.5, -4.8, True, False, [(37.0, -5.8), (38.0, -2.0)])
    add("galicia_spain", "Galicia & Basque Country", "Europe", "SPA", "Mountains", 24, 2200, 43.0, -5.5, True, False, [(43.2, -2.4)])
    add("lisbon", "Lisbon & Alentejo", "Europe", "POR", "Hills", 24, 2000, 38.6, -8.5, True, True, [(37.3, -8.0)])
    add("porto", "Porto & Beira", "Europe", "POR", "Hills", 20, 1800, 40.8, -8.0, True, False)
    add("flanders_brabant", "Flanders & Brabant", "Europe", "BEL", "Plains", 36, 2800, 51.0, 4.1, True, True, [(51.1, 3.0)])
    add("wallonia", "Wallonia", "Europe", "BEL", "Hills", 28, 2200, 50.3, 4.9, False, False)
    add("holland", "Holland & Utrecht", "Europe", "HOL", "Plains", 40, 3000, 52.3, 5.3, True, True, [(53.0, 6.2), (51.5, 4.8)])
    add("switzerland", "Switzerland", "Europe", "SWI", "Mountains", 34, 2400, 46.8, 8.2, False, True, [(46.3, 7.0), (47.4, 9.0)])
    add("luxembourg", "Luxembourg", "Europe", "LUX", "Forest", 14, 900, 49.7, 6.1, False, True)

    # ==================== EUROPE: NORDICS (7) ====================
    add("zealand", "Zealand & Jutland", "Europe", "DEN", "Plains", 28, 2000, 56.2, 9.6, True, True, [(55.6, 12.2)])
    add("iceland", "Iceland", "Europe", "DEN", "Mountains", 10, 600, 64.9, -18.5, True, False)
    add("christiania", "Christiania (Oslo)", "Europe", "NOR", "Mountains", 24, 1800, 60.2, 10.7, True, True)
    add("bergen", "Bergen & Western Norway", "Europe", "NOR", "Mountains", 18, 1400, 60.8, 6.2, True, False, [(58.5, 6.5)])
    add("finnmark", "Trondheim & Finnmark", "Europe", "NOR", "Mountains", 14, 1100, 65.5, 14.5, True, False, [(69.5, 22.0)])
    add("svealand", "Svealand & Götaland", "Europe", "SWE", "Forest", 32, 2600, 58.6, 15.6, True, True, [(56.4, 14.0), (59.6, 17.8)])
    add("norrland", "Norrland", "Europe", "SWE", "Forest", 18, 1400, 64.5, 18.0, True, False, [(67.0, 20.0)])

    # ==================== EUROPE: BALKANS & THRACE (14) ====================
    add("belgrade", "Belgrade & Šumadija", "Europe", "SER", "Hills", 22, 2200, 44.3, 20.6, False, True)
    add("nis", "Niš & Morava", "Europe", "SER", "Mountains", 18, 1800, 43.3, 21.8, False, False)
    add("vardar_macedonia", "Vardar Macedonia", "Europe", "SER", "Mountains", 16, 1600, 41.7, 21.6, False, False)
    add("montenegro", "Montenegro", "Europe", "MNT", "Mountains", 12, 1000, 42.7, 19.2, True, True)
    add("wallachia", "Wallachia", "Europe", "ROM", "Plains", 28, 2800, 44.5, 25.5, False, True, [(44.3, 23.6)])
    add("moldavia", "Moldavia & Dobruja", "Europe", "ROM", "Plains", 24, 2400, 46.5, 27.6, True, False, [(44.5, 28.3)])
    add("sofia", "Sofia & Western Bulgaria", "Europe", "BUL", "Mountains", 22, 2200, 42.7, 23.4, False, True)
    add("rumelia", "Eastern Rumelia & Varna", "Europe", "BUL", "Plains", 22, 2200, 42.4, 26.8, True, False, [(43.3, 27.6), (41.2, 25.4)])
    add("attica", "Attica & Peloponnese", "Europe", "GRE", "Hills", 24, 2000, 37.9, 22.8, True, True, [(37.2, 22.0)])
    add("salonika", "Thessaly & Salonika", "Europe", "GRE", "Mountains", 22, 2000, 40.3, 22.4, True, False)
    add("crete", "Crete & Aegean Islands", "Europe", "GRE", "Hills", 14, 1100, 35.2, 24.8, True, False)
    add("albania", "Albania", "Europe", "ALB", "Mountains", 14, 1200, 41.1, 20.0, True, True)
    add("constantinople", "Constantinople & Thrace", "Europe", "OTT", "Hills", 36, 2800, 41.3, 28.4, True, True, [(41.6, 26.8)])
    add("gallipoli", "Gallipoli & Dardanelles", "Europe", "OTT", "Hills", 18, 1600, 40.3, 26.4, True, False)

    # ==================== ASIA: OTTOMAN MIDDLE EAST (12) ====================
    add("hudavendigar", "Western Anatolia (Smyrna)", "Asia", "OTT", "Hills", 26, 2400, 38.7, 28.5, True, False, [(40.0, 28.8), (37.3, 28.5)])
    add("ankara", "Central Anatolia (Ankara)", "Asia", "OTT", "Hills", 22, 2400, 39.5, 33.2, False, False, [(37.8, 32.5)])
    add("trebizond", "Trebizond & Pontus", "Asia", "OTT", "Mountains", 16, 1600, 40.8, 39.2, True, False, [(41.4, 35.5)])
    add("erzurum", "Eastern Anatolia (Erzurum)", "Asia", "OTT", "Mountains", 16, 1800, 39.5, 41.5, False, False, [(38.5, 43.2)])
    add("cilicia", "Cilicia & Adana", "Asia", "OTT", "Hills", 18, 1600, 37.0, 35.5, True, False)
    add("syria", "Syria (Damascus & Aleppo)", "Asia", "OTT", "Desert", 24, 2400, 34.8, 37.5, True, False, [(36.2, 37.2), (33.5, 36.4)])
    add("palestine", "Jerusalem & Palestine", "Asia", "OTT", "Hills", 20, 1600, 31.8, 35.2, True, False)
    add("mosul", "Mosul", "Asia", "OTT", "Hills", 16, 1500, 36.2, 43.0, False, False)
    add("baghdad", "Mesopotamia (Baghdad)", "Asia", "OTT", "Plains", 24, 2200, 33.3, 44.3, False, False, [(33.5, 41.5)])
    add("basra", "Basra & Shatt al-Arab", "Asia", "OTT", "Plains", 18, 1400, 30.5, 47.4, True, False)
    add("hejaz", "Hejaz (Mecca & Medina)", "Asia", "OTT", "Desert", 16, 1500, 23.5, 39.5, True, False, [(26.5, 37.5), (21.4, 39.8)])
    add("yemen_asir", "Asir & Ottoman Yemen", "Asia", "OTT", "Mountains", 14, 1400, 15.5, 43.8, True, False)

    # ==================== ASIA: ARABIA, PERSIA, AFGHANISTAN (11) ====================
    add("nejd", "Nejd (Riyadh)", "Asia", "SAU", "Desert", 14, 1400, 24.5, 45.5, False, True, [(27.5, 42.5), (21.0, 46.5)])
    add("al_hasa", "Al-Hasa", "Asia", "SAU", "Desert", 12, 1000, 26.2, 49.6, True, False)
    add("oman", "Muscat & Trucial Oman", "Asia", "ENG", "Desert", 14, 1000, 22.5, 57.5, True, False, [(24.5, 54.5)])
    add("aden", "Aden & Hadhramaut", "Asia", "ENG", "Desert", 14, 1000, 14.2, 47.5, True, False, [(16.5, 51.5)])
    add("tehran", "Tehran & Central Persia", "Asia", "PER", "Mountains", 24, 2400, 35.5, 51.5, True, True, [(33.5, 52.0)])
    add("persian_azerbaijan", "Tabriz & Persian Azerbaijan", "Asia", "PER", "Mountains", 18, 1800, 37.8, 46.5, False, False)
    add("khorasan", "Khorasan", "Asia", "PER", "Desert", 16, 1600, 35.5, 58.5, False, False, [(32.0, 58.0)])
    add("fars", "Fars & Kerman", "Asia", "PER", "Mountains", 18, 1600, 29.2, 54.0, True, False, [(27.5, 58.5)])
    add("khuzestan", "Arabistan (Khuzestan)", "Asia", "PER", "Plains", 18, 1400, 31.5, 49.0, True, False)
    add("kabul", "Kabul & Badakhshan", "Asia", "AFG", "Mountains", 16, 1800, 34.8, 68.5, False, True, [(36.5, 67.5)])
    add("herat", "Herat & Kandahar", "Asia", "AFG", "Mountains", 14, 1500, 32.5, 64.5, False, False, [(34.3, 62.2)])

    # ==================== ASIA: RUSSIAN CAUCASUS, CENTRAL ASIA, SIBERIA (15) ====================
    add("georgia", "Tiflis & Transcaucasia", "Asia", "RUS", "Mountains", 22, 2000, 41.8, 44.2, True, False, [(40.2, 44.5)])
    add("azerbaijan_rus", "Baku & Elizavetpol", "Asia", "RUS", "Hills", 28, 1800, 40.5, 48.5, True, False)
    add("ural_perm", "Perm & Urals", "Asia", "RUS", "Forest", 24, 2400, 58.0, 58.0, False, False, [(61.5, 58.0)])
    add("orenburg", "Orenburg & Kazakh Steppe", "Asia", "RUS", "Plains", 20, 2200, 51.0, 58.0, False, False, [(49.0, 68.0)])
    add("transcaspia", "Transcaspia (Ashgabat)", "Asia", "RUS", "Desert", 14, 1200, 40.5, 58.0, True, False)
    add("turkestan_tashkent", "Russian Turkestan", "Asia", "RUS", "Mountains", 22, 2400, 42.5, 69.0, False, False, [(40.5, 74.0), (44.0, 77.0)])
    add("omsk", "Western Siberia (Omsk)", "Asia", "RUS", "Plains", 22, 2200, 56.0, 73.0, False, False, [(62.0, 70.0)])
    add("tomsk", "Tomsk & Altai", "Asia", "RUS", "Forest", 20, 2000, 55.0, 84.0, False, False, [(52.0, 84.0)])
    add("yeniseisk", "Yeniseisk (Krasnoyarsk)", "Asia", "RUS", "Forest", 16, 1500, 61.0, 93.0, True, False, [(67.0, 90.0)])
    add("irkutsk", "Irkutsk", "Asia", "RUS", "Forest", 18, 1600, 55.0, 104.0, False, False)
    add("transbaikal", "Transbaikalia", "Asia", "RUS", "Hills", 14, 1400, 52.5, 114.0, False, False)
    add("yakutsk", "Yakutsk", "Asia", "RUS", "Tundra", 12, 900, 64.0, 127.0, True, False, [(67.0, 140.0)])
    add("amur", "Amur Oblast", "Asia", "RUS", "Forest", 14, 1200, 52.5, 128.0, False, False)
    add("primorye", "Primorye (Vladivostok)", "Asia", "RUS", "Forest", 22, 1800, 45.0, 134.5, True, False, [(51.0, 139.0)])
    add("kamchatka", "Kamchatka & Chukotka", "Asia", "RUS", "Tundra", 10, 700, 58.0, 159.0, True, False, [(64.0, 168.0)])

    # ==================== ASIA: INDIA, SEA, INDONESIA, PHILIPPINES (24) ====================
    add("punjab", "Punjab & Kashmir", "Asia", "RAJ", "Mountains", 28, 3600, 32.0, 74.5, False, False, [(34.0, 76.5)])
    add("delhi", "Delhi & United Provinces", "Asia", "RAJ", "Plains", 40, 5200, 27.5, 79.0, False, True, [(26.8, 82.0)])
    add("sindh", "Sindh & Baluchistan", "Asia", "RAJ", "Desert", 20, 2200, 26.5, 67.5, True, False, [(28.0, 64.5)])
    add("rajputana", "Rajputana & Central India", "Asia", "RAJ", "Plains", 28, 3600, 25.0, 74.5, False, False)
    add("bengal", "Bengal & Assam", "Asia", "RAJ", "Jungle", 42, 5400, 24.0, 88.5, True, False, [(26.2, 92.5)])
    add("bombay", "Bombay Presidency", "Asia", "RAJ", "Hills", 34, 3800, 19.5, 74.5, True, False, [(22.0, 71.5)])
    add("madras", "Madras & Deccan", "Asia", "RAJ", "Plains", 34, 4200, 14.5, 78.5, True, False, [(10.5, 77.5)])
    add("burma", "British Burma", "Asia", "RAJ", "Jungle", 24, 2800, 20.5, 96.0, True, False, [(16.8, 96.2), (24.5, 97.0)])
    add("ceylon", "Ceylon", "Asia", "ENG", "Jungle", 18, 1200, 7.6, 80.7, True, False)
    add("malaya", "British Malaya & Singapore", "Asia", "ENG", "Jungle", 28, 1600, 3.8, 102.2, True, False, [(1.4, 103.8)])
    add("sarawak", "British Borneo & Sarawak", "Asia", "ENG", "Jungle", 16, 1000, 3.5, 114.5, True, False, [(5.5, 117.0)])
    add("bangkok", "Lower Siam (Bangkok)", "Asia", "SIA", "Jungle", 22, 2000, 13.8, 100.5, True, True, [(15.2, 103.5)])
    add("chiang_mai", "Upper Siam (Lanna)", "Asia", "SIA", "Hills", 14, 1400, 18.5, 99.5, False, False)
    add("tonkin", "Tonkin", "Asia", "FRA", "Hills", 22, 2200, 21.3, 105.5, True, False)
    add("annam", "Annam", "Asia", "FRA", "Jungle", 18, 1800, 16.0, 107.8, True, False)
    add("cochinchina", "Cochinchina & Cambodia", "Asia", "FRA", "Jungle", 22, 2200, 11.2, 105.8, True, False)
    add("laos", "French Laos", "Asia", "FRA", "Jungle", 12, 1100, 19.0, 103.0, False, False)
    add("sumatra", "Sumatra", "Asia", "HOL", "Jungle", 26, 2200, -0.5, 101.5, True, False, [(3.5, 98.5), (-3.5, 103.5)])
    add("java", "Java (Batavia)", "Asia", "HOL", "Jungle", 36, 3600, -7.2, 109.5, True, False, [(-6.5, 106.8), (-7.8, 113.0)])
    add("borneo_dutch", "Dutch Borneo", "Asia", "HOL", "Jungle", 18, 1200, -1.0, 114.0, True, False)
    add("celebes", "Celebes & Moluccas", "Asia", "HOL", "Jungle", 18, 1200, -1.8, 120.5, True, False, [(-3.0, 128.0)])
    add("west_new_guinea", "Dutch New Guinea", "Asia", "HOL", "Jungle", 10, 700, -4.0, 137.0, True, False)
    add("luzon", "Luzon (Manila)", "Asia", "USA", "Jungle", 24, 2000, 15.2, 120.8, True, False)
    add("mindanao", "Visayas & Mindanao", "Asia", "USA", "Jungle", 18, 1600, 8.2, 124.5, True, False, [(10.8, 123.5)])

    # ==================== ASIA: CHINA, MONGOLIA, JAPAN (23) ====================
    add("zhili", "Zhili (Peking)", "Asia", "CHI", "Plains", 34, 4200, 39.2, 116.4, True, True)
    add("manchuria", "South Manchuria (Fengtian)", "Asia", "CHI", "Plains", 28, 3200, 42.0, 123.5, True, False, [(40.5, 122.0)])
    add("heilongjiang", "North Manchuria", "Asia", "CHI", "Forest", 22, 2400, 47.0, 126.5, False, False, [(45.8, 129.0)])
    add("inner_mongolia", "Chahar & Suiyuan", "Asia", "CHI", "Plains", 16, 1800, 41.5, 111.5, False, False)
    add("shandong", "Shandong", "Asia", "CHI", "Plains", 28, 3600, 36.6, 117.5, True, False)
    add("kiautschou", "Kiautschou Bay (Tsingtao)", "Asia", "GER", "Hills", 18, 900, 36.1, 120.4, True, False)
    add("jiangsu", "Jiangsu & Shanghai", "Asia", "CHI", "Plains", 38, 4200, 32.0, 119.5, True, False, [(31.2, 121.4)])
    add("zhejiang", "Zhejiang & Fujian", "Asia", "CHI", "Hills", 28, 3400, 27.5, 119.0, True, False, [(25.8, 118.2)])
    add("guangdong", "Guangdong (Canton)", "Asia", "CHI", "Hills", 32, 3800, 23.5, 113.0, True, False)
    add("hong_kong", "Hong Kong", "Asia", "ENG", "Hills", 24, 900, 22.3, 114.2, True, False)
    add("hubei", "Hubei & Hunan", "Asia", "CHI", "Plains", 28, 3800, 29.5, 112.5, False, False)
    add("sichuan", "Sichuan", "Asia", "CHI", "Mountains", 26, 4000, 30.5, 104.0, False, False)
    add("shanxi", "Shanxi & Henan", "Asia", "CHI", "Hills", 24, 3400, 35.5, 112.5, False, False)
    add("shaanxi", "Shaanxi & Gansu", "Asia", "CHI", "Hills", 20, 2800, 35.5, 105.5, False, False, [(38.5, 100.5)])
    add("yunnan", "Yunnan & Guangxi", "Asia", "CHI", "Mountains", 20, 2800, 24.5, 103.5, False, False, [(23.5, 108.5)])
    add("xinjiang", "Xinjiang", "Asia", "CHI", "Desert", 14, 1500, 41.5, 85.0, False, False, [(44.0, 88.0)])
    add("tibet", "Tibet", "Asia", "CHI", "Mountains", 12, 1200, 31.5, 88.0, False, False, [(30.0, 94.0)])
    add("urga", "Outer Mongolia (Urga)", "Asia", "MON", "Plains", 14, 1400, 47.5, 105.0, False, True, [(48.0, 95.0), (47.0, 114.0)])
    add("chosen", "Chosen (Korea)", "Asia", "JAP", "Hills", 28, 3000, 37.5, 127.0, True, False, [(39.5, 126.5), (35.5, 128.0)])
    add("taiwan", "Taiwan (Formosa)", "Asia", "JAP", "Hills", 20, 1600, 23.7, 121.0, True, False)
    add("kyushu", "Kyushu & Shikoku", "Asia", "JAP", "Hills", 26, 2400, 32.8, 131.5, True, False, [(33.8, 133.5)])
    add("kanto", "Honshu (Tokyo & Osaka)", "Asia", "JAP", "Hills", 46, 4000, 35.7, 138.8, True, True, [(34.7, 135.5), (38.5, 140.5)])
    add("hokkaido", "Hokkaido & Karafuto", "Asia", "JAP", "Forest", 20, 1600, 43.3, 142.5, True, False, [(47.5, 142.5)])

    # ==================== AFRICA (39) ====================
    add("morocco", "French Morocco", "Africa", "FRA", "Hills", 20, 2000, 32.5, -6.5, True, False)
    add("spanish_morocco", "Spanish Morocco", "Africa", "SPA", "Hills", 12, 900, 35.2, -4.5, True, False)
    add("algiers", "Algiers", "Africa", "FRA", "Hills", 24, 2000, 36.2, 3.5, True, False, [(35.8, 6.5)])
    add("oran", "Oran & Algerian Sahara", "Africa", "FRA", "Desert", 16, 1500, 31.0, 1.5, True, False, [(25.0, 4.0)])
    add("tunisia", "Tunisia", "Africa", "FRA", "Hills", 18, 1500, 35.0, 9.8, True, False)
    add("tripolitania", "Tripolitania", "Africa", "ITA", "Desert", 14, 1200, 30.5, 13.5, True, False)
    add("cyrenaica", "Cyrenaica", "Africa", "ITA", "Desert", 12, 1000, 30.0, 21.5, True, False, [(25.0, 21.0)])
    add("cairo", "Lower Egypt & Suez", "Africa", "ENG", "Desert", 32, 2600, 30.2, 31.2, True, False, [(30.8, 29.0)])
    add("upper_egypt", "Upper Egypt", "Africa", "ENG", "Desert", 18, 1800, 25.5, 32.0, True, False)
    add("sudan", "Anglo-Egyptian Sudan", "Africa", "ENG", "Desert", 18, 2000, 15.5, 32.5, True, False, [(19.0, 34.0)])
    add("darfur", "Darfur & South Sudan", "Africa", "ENG", "Plains", 14, 1500, 10.5, 27.5, False, False, [(6.5, 30.5)])
    add("mauritania", "Mauritania", "Africa", "FRA", "Desert", 10, 900, 20.0, -11.5, True, False)
    add("senegal", "Senegal & Gambia", "Africa", "FRA", "Plains", 16, 1400, 14.5, -14.8, True, False)
    add("french_sudan", "French Sudan (Mali)", "Africa", "FRA", "Desert", 14, 1600, 16.5, -4.0, False, False, [(13.0, -7.5)])
    add("guinea_ivory", "Guinea & Ivory Coast", "Africa", "FRA", "Jungle", 18, 1600, 9.0, -7.0, True, False, [(7.5, -4.5)])
    add("niger_chad", "French Niger & Chad", "Africa", "FRA", "Desert", 14, 1500, 16.0, 12.5, False, False, [(14.5, 19.0)])
    add("liberia", "Liberia", "Africa", "LIB", "Jungle", 12, 900, 6.5, -9.5, True, True)
    add("gold_coast", "Gold Coast & Sierra Leone", "Africa", "ENG", "Jungle", 18, 1400, 7.5, -1.5, True, False, [(8.5, -11.8)])
    add("nigeria", "Nigeria", "Africa", "ENG", "Jungle", 26, 3200, 9.5, 7.5, True, False, [(6.5, 4.5), (12.0, 9.0)])
    add("kamerun", "Kamerun", "Africa", "GER", "Jungle", 18, 1600, 5.5, 12.5, True, False)
    add("french_equatorial", "French Equatorial Africa", "Africa", "FRA", "Jungle", 16, 1500, 0.5, 14.5, True, False, [(5.5, 19.5)])
    add("belgian_congo_west", "Belgian Congo (Leopoldville)", "Africa", "BEL", "Jungle", 22, 2200, -1.5, 20.5, True, False, [(-4.3, 15.3)])
    add("katanga", "Katanga & Kivu", "Africa", "BEL", "Hills", 22, 1800, -6.5, 26.5, False, False, [(-1.0, 27.5)])
    add("addis_ababa", "Abyssinia (Addis Ababa)", "Africa", "ETH", "Mountains", 20, 2400, 9.5, 39.0, False, True, [(12.5, 38.0)])
    add("ogaden", "Ogaden & Harar", "Africa", "ETH", "Desert", 12, 1200, 7.0, 44.0, False, False)
    add("eritrea", "Italian Eritrea & Somaliland", "Africa", "ITA", "Desert", 14, 1200, 15.0, 39.0, True, False, [(4.5, 46.5)])
    add("british_somaliland", "British Somaliland", "Africa", "ENG", "Desert", 10, 800, 9.8, 46.0, True, False)
    add("british_east_africa", "British East Africa (Kenya)", "Africa", "ENG", "Plains", 18, 1600, 0.5, 37.5, True, False)
    add("uganda", "Uganda Protectorate", "Africa", "ENG", "Jungle", 14, 1400, 1.5, 32.5, False, False)
    add("tanganyika", "Deutsch-Ostafrika (Tanganyika)", "Africa", "GER", "Plains", 22, 2200, -6.3, 35.0, True, False, [(-3.0, 32.0), (-9.0, 37.0)])
    add("angola", "Portuguese Angola", "Africa", "POR", "Plains", 18, 1600, -12.0, 17.5, True, False)
    add("mozambique", "Portuguese Mozambique", "Africa", "POR", "Plains", 18, 1800, -16.5, 36.5, True, False, [(-23.5, 34.5)])
    add("northern_rhodesia", "Northern Rhodesia", "Africa", "ENG", "Plains", 16, 1200, -13.5, 27.5, False, False)
    add("southern_rhodesia", "Southern Rhodesia", "Africa", "ENG", "Plains", 18, 1300, -19.0, 29.5, False, False)
    add("bechuanaland", "Bechuanaland", "Africa", "ENG", "Desert", 12, 800, -22.5, 24.0, False, False)
    add("suedwestafrika", "Deutsch-Südwestafrika", "Africa", "GER", "Desert", 16, 1100, -22.5, 17.0, True, False)
    add("transvaal", "Transvaal & Orange Free State", "Africa", "SAF", "Hills", 26, 1800, -26.5, 27.5, False, False)
    add("cape_colony", "Cape Colony & Natal", "Africa", "SAF", "Hills", 28, 2000, -32.0, 22.5, True, True, [(-29.5, 30.5)])
    add("madagascar", "Madagascar", "Africa", "FRA", "Jungle", 16, 1500, -19.0, 46.5, True, False)

    # ==================== NORTH & CENTRAL AMERICA (28) ====================
    add("greenland", "Greenland", "North America", "DEN", "Tundra", 8, 400, 66.0, -43.0, True, False, [(71.0, -38.0)])
    add("newfoundland", "Newfoundland & Labrador", "North America", "ENG", "Forest", 14, 900, 49.0, -56.0, True, False, [(54.0, -61.0)])
    add("quebec", "Quebec & Maritimes", "North America", "CAN", "Forest", 28, 2400, 47.0, -71.0, True, False, [(45.5, -64.0), (52.0, -72.0)])
    add("ontario", "Ontario", "North America", "CAN", "Forest", 32, 2600, 45.5, -79.5, False, True, [(49.5, -86.0)])
    add("manitoba", "Manitoba & Saskatchewan", "North America", "CAN", "Plains", 20, 1600, 51.5, -101.0, False, False)
    add("alberta", "Alberta", "North America", "CAN", "Plains", 18, 1300, 53.5, -114.5, False, False)
    add("british_columbia", "British Columbia", "North America", "CAN", "Mountains", 20, 1400, 53.0, -124.0, True, False, [(49.3, -123.0)])
    add("yukon_nwt", "Yukon & Northwest Territories", "North America", "CAN", "Tundra", 10, 600, 64.0, -120.0, True, False, [(64.0, -136.0)])
    add("alaska", "Territory of Alaska", "North America", "USA", "Tundra", 14, 800, 64.0, -152.0, True, False, [(61.5, -148.0)])
    add("new_england", "New England", "North America", "USA", "Forest", 34, 2400, 43.2, -71.5, True, False)
    add("mid_atlantic", "New York & Washington D.C.", "North America", "USA", "Plains", 54, 4200, 40.7, -75.5, True, True, [(38.9, -77.0)])
    add("dixie", "Virginia & Carolinas", "North America", "USA", "Plains", 32, 2800, 36.2, -79.5, True, False)
    add("deep_south", "Georgia & Florida", "North America", "USA", "Plains", 28, 2500, 31.5, -83.0, True, False, [(27.5, -81.5)])
    add("midwest", "Illinois & Great Lakes", "North America", "USA", "Plains", 44, 3800, 41.5, -88.0, False, False, [(43.0, -84.5), (39.5, -84.0)])
    add("louisiana_texas", "Texas & Louisiana", "North America", "USA", "Plains", 34, 3000, 31.0, -96.5, True, False, [(30.5, -91.5)])
    add("great_plains", "Great Plains", "North America", "USA", "Plains", 26, 2200, 41.5, -99.5, False, False, [(46.5, -100.5)])
    add("rockies", "Rocky Mountains", "North America", "USA", "Mountains", 22, 1600, 42.5, -110.5, False, False, [(47.0, -112.0)])
    add("southwest_us", "Arizona & New Mexico", "North America", "USA", "Desert", 18, 1200, 34.0, -109.0, False, False)
    add("california", "California", "North America", "USA", "Hills", 36, 2600, 36.5, -119.5, True, False, [(34.0, -118.2)])
    add("pacific_nw", "Oregon & Washington", "North America", "USA", "Forest", 24, 1800, 45.5, -121.5, True, False)
    add("panama_canal", "Panama Canal Zone", "North America", "USA", "Jungle", 22, 900, 9.0, -79.8, True, False)
    add("sonora", "Sonora & Baja California", "North America", "MEX", "Desert", 16, 1400, 28.5, -111.0, True, False)
    add("chihuahua", "Chihuahua & Coahuila", "North America", "MEX", "Desert", 18, 1600, 27.5, -104.0, False, False)
    add("mexico_city", "Central Mexico", "North America", "MEX", "Mountains", 28, 2800, 20.0, -99.5, True, True)
    add("veracruz", "Veracruz & Yucatán", "North America", "MEX", "Jungle", 20, 1800, 19.2, -92.5, True, False, [(20.5, -88.8)])
    add("cuba", "Cuba", "North America", "CUB", "Jungle", 20, 1500, 21.8, -79.0, True, True)
    add("jamaica_bahamas", "British West Indies", "North America", "ENG", "Jungle", 16, 1000, 18.2, -77.3, True, False, [(24.5, -76.5), (19.0, -70.5)])
    add("central_america", "Central America", "North America", "MEX", "Jungle", 16, 1400, 13.5, -86.5, True, False, [(15.2, -90.2)])

    # ==================== SOUTH AMERICA (25) ====================
    add("bogota", "Bogotá & Magdalena", "South America", "COL", "Mountains", 22, 2000, 5.5, -73.8, True, True, [(9.5, -74.5)])
    add("panama_colombia", "Antioquia & Chocó", "South America", "COL", "Jungle", 16, 1300, 5.5, -76.5, True, False)
    add("caracas", "Caracas & Maracaibo", "South America", "VEN", "Hills", 20, 1600, 9.8, -68.5, True, True)
    add("orinoco", "Guayana & Orinoco", "South America", "VEN", "Jungle", 14, 1000, 6.5, -63.5, True, False)
    add("guianas", "British, Dutch & French Guianas", "South America", "ENG", "Jungle", 14, 900, 5.2, -56.5, True, False)
    add("quito", "Ecuador", "South America", "ECU", "Mountains", 16, 1400, -1.5, -78.5, True, True)
    add("lima", "Lima & Northern Peru", "South America", "PRU", "Mountains", 20, 1800, -9.5, -76.5, True, True)
    add("cuzco", "Cuzco & Arequipa", "South America", "PRU", "Mountains", 16, 1400, -14.5, -72.0, True, False)
    add("la_paz", "La Paz & Altiplano", "South America", "BOL", "Mountains", 16, 1400, -17.5, -67.0, False, True)
    add("santa_cruz", "Santa Cruz & Beni", "South America", "BOL", "Jungle", 14, 1100, -15.5, -62.5, False, False)
    add("amazonas", "Amazonas", "South America", "BRA", "Jungle", 14, 1200, -4.5, -63.5, False, False, [(-8.0, -68.0)])
    add("para", "Pará & Maranhão", "South America", "BRA", "Jungle", 18, 1600, -3.5, -49.5, True, False)
    add("bahia", "Bahia & Pernambuco", "South America", "BRA", "Plains", 22, 2200, -10.5, -40.5, True, False)
    add("minas_gerais", "Minas Gerais & Goiás", "South America", "BRA", "Hills", 24, 2400, -16.5, -46.5, False, False)
    add("rio_de_janeiro", "Rio de Janeiro & São Paulo", "South America", "BRA", "Hills", 34, 3000, -22.8, -45.0, True, True)
    add("rio_grande_sul", "Rio Grande do Sul", "South America", "BRA", "Plains", 20, 1800, -29.0, -52.5, True, False)
    add("paraguay", "Paraguay", "South America", "PAR", "Plains", 14, 1200, -23.5, -58.0, False, True)
    add("uruguay", "Uruguay", "South America", "URU", "Plains", 18, 1200, -33.0, -56.0, True, True)
    add("atacama", "Atacama & Antofagasta", "South America", "CHL", "Desert", 16, 1000, -23.0, -69.5, True, False)
    add("santiago", "Central Chile", "South America", "CHL", "Mountains", 22, 1800, -33.5, -70.8, True, True)
    add("araucania", "Southern Chile", "South America", "CHL", "Mountains", 14, 1100, -43.5, -72.5, True, False)
    add("buenos_aires", "Buenos Aires & Pampas", "South America", "ARG", "Plains", 32, 2600, -35.5, -60.5, True, True)
    add("cordoba", "Córdoba & Chaco", "South America", "ARG", "Plains", 20, 1800, -28.0, -63.0, False, False)
    add("mendoza", "Mendoza & Cuyo", "South America", "ARG", "Mountains", 16, 1200, -32.8, -68.5, False, False)
    add("patagonia", "Patagonia", "South America", "ARG", "Hills", 14, 1000, -44.5, -67.5, True, False, [(-50.5, -70.0)])

    # ==================== OCEANIA & PACIFIC (10) ====================
    add("western_australia", "Western Australia", "Oceania", "AST", "Desert", 18, 1200, -26.0, 121.0, True, False, [(-31.9, 116.0)])
    add("northern_territory", "Northern Territory", "Oceania", "AST", "Desert", 10, 600, -19.0, 133.5, True, False)
    add("queensland", "Queensland", "Oceania", "AST", "Plains", 20, 1400, -22.5, 144.5, True, False, [(-27.5, 152.5)])
    add("new_south_wales", "New South Wales & Victoria", "Oceania", "AST", "Plains", 30, 2200, -34.0, 147.0, True, True, [(-37.8, 145.0)])
    add("south_australia", "South Australia & Tasmania", "Oceania", "AST", "Plains", 18, 1300, -31.0, 135.5, True, False, [(-42.0, 146.5)])
    add("papua", "Territory of Papua", "Oceania", "AST", "Jungle", 10, 700, -8.5, 146.0, True, False)
    add("kaiser_wilhelmsland", "German New Guinea", "Oceania", "GER", "Jungle", 12, 800, -5.0, 144.5, True, False)
    add("north_island", "North Island (Wellington)", "Oceania", "NZL", "Hills", 18, 1200, -39.0, 175.8, True, True)
    add("south_island", "South Island", "Oceania", "NZL", "Mountains", 14, 1000, -43.8, 170.5, True, False)
    add("hawaii", "Territory of Hawaii", "Oceania", "USA", "Jungle", 16, 900, 20.8, -156.5, True, False)

    return P


def build_admin0_1914_mapping():
    """Memetakan seluruh entitas Natural Earth admin_0 modern ke pemilik Juli 1914."""
    return {
        "Germany": "GER", "Cameroon": "GER", "Togo": "GER", "Namibia": "GER",
        "United Republic of Tanzania": "GER", "Rwanda": "GER", "Burundi": "GER",
        "Austria": "AUH", "Czechia": "AUH", "Slovakia": "AUH", "Hungary": "AUH",
        "Slovenia": "AUH", "Croatia": "AUH", "Bosnia and Herzegovina": "AUH",
        "Turkey": "OTT", "Syria": "OTT", "Lebanon": "OTT", "Israel": "OTT",
        "Palestine": "OTT", "Jordan": "OTT", "Iraq": "OTT",
        "Russia": "RUS", "Finland": "RUS", "Aland": "RUS", "Estonia": "RUS",
        "Latvia": "RUS", "Lithuania": "RUS", "Belarus": "RUS", "Ukraine": "RUS",
        "Moldova": "RUS", "Poland": "RUS", "Georgia": "RUS", "Armenia": "RUS",
        "Azerbaijan": "RUS", "Kazakhstan": "RUS", "Uzbekistan": "RUS",
        "Turkmenistan": "RUS", "Kyrgyzstan": "RUS", "Tajikistan": "RUS",
        "France": "FRA", "Morocco": "FRA", "Algeria": "FRA", "Tunisia": "FRA",
        "Mauritania": "FRA", "Senegal": "FRA", "Mali": "FRA", "Guinea": "FRA",
        "Ivory Coast": "FRA", "Burkina Faso": "FRA", "Niger": "FRA", "Chad": "FRA",
        "Benin": "FRA", "Central African Republic": "FRA", "Gabon": "FRA",
        "Republic of the Congo": "FRA", "Madagascar": "FRA", "Djibouti": "FRA",
        "Vietnam": "FRA", "Laos": "FRA", "Cambodia": "FRA", "Comoros": "FRA",
        "United Kingdom": "ENG", "Ireland": "ENG", "Isle of Man": "ENG",
        "Guernsey": "ENG", "Jersey": "ENG", "Egypt": "ENG", "Sudan": "ENG",
        "South Sudan": "ENG", "Kenya": "ENG", "Uganda": "ENG", "Nigeria": "ENG",
        "Ghana": "ENG", "Sierra Leone": "ENG", "Gambia": "ENG", "Zambia": "ENG",
        "Zimbabwe": "ENG", "Botswana": "ENG", "Malawi": "ENG", "Somaliland": "ENG",
        "Malaysia": "ENG", "Brunei": "ENG", "Singapore": "ENG", "Sri Lanka": "ENG",
        "Cyprus": "ENG", "Northern Cyprus": "ENG", "Malta": "ENG",
        "Hong Kong S.A.R.": "ENG", "Oman": "ENG", "Kuwait": "ENG",
        "Bahrain": "ENG", "Qatar": "ENG", "United Arab Emirates": "ENG",
        "Yemen": "ENG", "Guyana": "ENG", "Suriname": "ENG", "Belize": "ENG",
        "Jamaica": "ENG", "The Bahamas": "ENG", "Trinidad and Tobago": "ENG",
        "Barbados": "ENG", "Fiji": "ENG", "Solomon Islands": "AST",
        "India": "RAJ", "Pakistan": "RAJ", "Bangladesh": "RAJ", "Myanmar": "RAJ",
        "Nepal": "RAJ", "Bhutan": "RAJ", "Siachen Glacier": "RAJ",
        "Canada": "CAN", "Australia": "AST", "Papua New Guinea": "AST",
        "New Zealand": "NZL", "South Africa": "SAF", "Lesotho": "SAF", "eSwatini": "SAF",
        "Republic of Serbia": "SER", "Kosovo": "SER", "North Macedonia": "SER",
        "Montenegro": "MNT", "Belgium": "BEL", "Democratic Republic of the Congo": "BEL",
        "Italy": "ITA", "San Marino": "ITA", "Vatican": "ITA", "Libya": "ITA",
        "Eritrea": "ITA", "Somalia": "ITA",
        "Japan": "JAP", "North Korea": "JAP", "South Korea": "JAP", "Taiwan": "JAP",
        "United States of America": "USA", "Philippines": "USA", "Puerto Rico": "USA",
        "Panama": "USA", "Guam": "USA",
        "China": "CHI", "Mongolia": "MON",
        "Spain": "SPA", "Andorra": "SPA", "Western Sahara": "FRA", "Equatorial Guinea": "SPA",
        "Portugal": "POR", "Angola": "POR", "Mozambique": "POR",
        "Guinea-Bissau": "POR", "East Timor": "POR", "Cabo Verde": "POR",
        "São Tomé and Principe": "POR", "Macao S.A.R": "POR",
        "Netherlands": "HOL", "Indonesia": "HOL",
        "Switzerland": "SWI", "Liechtenstein": "SWI",
        "Denmark": "DEN", "Greenland": "DEN", "Iceland": "DEN", "Faroe Islands": "DEN",
        "Norway": "NOR", "Sweden": "SWE", "Romania": "ROM", "Bulgaria": "BUL",
        "Greece": "GRE", "Albania": "ALB", "Luxembourg": "LUX",
        "Iran": "PER", "Afghanistan": "AFG", "Thailand": "SIA",
        "Saudi Arabia": "SAU", "Ethiopia": "ETH", "Liberia": "LIB",
        "Mexico": "MEX", "Guatemala": "MEX", "Honduras": "MEX",
        "El Salvador": "MEX", "Nicaragua": "MEX", "Costa Rica": "MEX",
        "Cuba": "CUB", "Haiti": "CUB", "Dominican Republic": "CUB",
        "Brazil": "BRA", "Argentina": "ARG", "Chile": "CHL",
        "Colombia": "COL", "Venezuela": "VEN", "Peru": "PRU", "Bolivia": "BOL",
        "Ecuador": "ECU", "Paraguay": "PAR", "Uruguay": "URU",
    }


def draw_geom(draw, geom, fill_val):
    polys = geom["coordinates"] if geom["type"] == "MultiPolygon" else [geom["coordinates"]]
    for poly in polys:
        ring = poly[0]
        pts = [lonlat_to_px(lon, lat) for lon, lat in ring]
        if len(pts) >= 3:
            draw.polygon(pts, fill=fill_val)


def rasterize_1914_country_grid(provinces):
    print("[1/5] Rasterizing real-world 1914 borders from Natural Earth admin_0 + admin_1...")
    country_ids = sorted(list({p["owner_id"] for p in provinces}))
    cid_to_idx = {cid: i + 1 for i, cid in enumerate(country_ids)}  # 0 = ocean/unassigned

    # Gunakan mode "I" (32-bit int) agar bisa menampung seluruh negara
    img = Image.new("I", (MAP_W, MAP_H), 0)
    draw = ImageDraw.Draw(img)

    admin0_map = build_admin0_1914_mapping()
    with open(GEO_ADMIN0, "r", encoding="utf-8") as f:
        d0 = json.load(f)

    for feat in d0["features"]:
        adm = feat["properties"].get("ADMIN", "")
        owner = admin0_map.get(adm)
        if owner and owner in cid_to_idx:
            draw_geom(draw, feat["geometry"], cid_to_idx[owner])

    # Terapkan penyesuaian batas historis Juli 1914 dari admin_1 (Public Domain)
    ger_idx = cid_to_idx["GER"]
    auh_idx = cid_to_idx["AUH"]
    rus_idx = cid_to_idx["RUS"]
    ott_idx = cid_to_idx["OTT"]
    eng_idx = cid_to_idx["ENG"]
    jap_idx = cid_to_idx["JAP"]
    bul_idx = cid_to_idx["BUL"]
    spa_idx = cid_to_idx["SPA"]

    ger_france = {"Bas-Rhin", "Haute-Rhin", "Moselle"}
    ger_poland = {
        "Lower Silesian", "Opole", "Lubusz", "West Pomeranian", "Pomeranian",
        "Greater Poland", "Kuyavian-Pomeranian", "Warmian-Masurian", "Silesian"
    }
    auh_poland = {"Lesser Poland", "Subcarpathian"}
    auh_ukraine = {"L'viv", "Ivano-Frankivs'k", "Ternopil'", "Chernivtsi", "Transcarpathia"}
    auh_romania = {
        "Alba", "Arad", "Bihor", "Bistrita-Nasaud", "Brasov", "Caras-Severin",
        "Cluj", "Covasna", "Harghita", "Hunedoara", "Maramures", "Mures",
        "Salaj", "Satu Mare", "Sibiu", "Timis"
    }
    auh_italy = {"Bozen", "Trento", "Gorizia", "Trieste"}
    ott_saudi = {"Tabuk", "Al Madinah", "Makkah", "Al Bahah", "`Asir", "Jizan"}
    ott_yemen = {
        "Al Hudaydah", "Hajjah", "Sa`dah", "Amran", "Al Mahwit", "Amanat Al Asimah",
        "Sana'a", "Dhamar", "Ibb", "Ta`izz", "Raymah", "Al Bayda'", "Ma'rib", "Al Jawf"
    }
    ger_png = {
        "East Sepik", "Sandaun", "Madang", "Morobe", "Eastern Highlands", "Chimbu",
        "Western Highlands", "Enga", "East New Britain", "West New Britain",
        "New Ireland", "Manus", "North Solomons"
    }

    with open(GEO_ADMIN1, "r", encoding="utf-8") as f:
        d1 = json.load(f)

    sakhalin_geoms = []
    schleswig_geoms = []
    thrace_geoms = []

    for feat in d1["features"]:
        props = feat["properties"]
        adm = props.get("admin", "")
        name = props.get("name", "")
        geom = feat["geometry"]

        if adm == "France" and name in ger_france:
            draw_geom(draw, geom, ger_idx)
        elif adm == "Poland":
            if name in ger_poland:
                draw_geom(draw, geom, ger_idx)
            elif name in auh_poland:
                draw_geom(draw, geom, auh_idx)
            else:
                draw_geom(draw, geom, rus_idx)
        elif adm == "Ukraine" and name in auh_ukraine:
            draw_geom(draw, geom, auh_idx)
        elif adm == "Russia" and name == "Kaliningrad":
            draw_geom(draw, geom, ger_idx)
        elif adm == "Russia" and name == "Sakhalin":
            sakhalin_geoms.append(geom)
        elif adm == "Lithuania" and name == "Klaipedos":
            draw_geom(draw, geom, ger_idx)
        elif adm == "Denmark" and name == "Syddanmark":
            schleswig_geoms.append(geom)
        elif adm == "Romania" and name in auh_romania:
            draw_geom(draw, geom, auh_idx)
        elif adm == "Italy" and name in auh_italy:
            draw_geom(draw, geom, auh_idx)
        elif adm == "Saudi Arabia" and name in ott_saudi:
            draw_geom(draw, geom, ott_idx)
        elif adm == "Yemen" and name in ott_yemen:
            draw_geom(draw, geom, ott_idx)
        elif adm == "Canada" and name == "Newfoundland and Labrador":
            draw_geom(draw, geom, eng_idx)
        elif adm == "Papua New Guinea" and name in ger_png:
            draw_geom(draw, geom, ger_idx)
        elif adm == "Greece" and name == "Anatoliki Makedonia kai Thraki":
            thrace_geoms.append(geom)

    # Potong persis sub-wilayah garis lintang/bujur historis
    def apply_clipped_override(geoms, lat_range=None, lon_range=None):
        if not geoms:
            return None
        tmp = Image.new("L", (MAP_W, MAP_H), 0)
        td = ImageDraw.Draw(tmp)
        for g in geoms:
            draw_geom(td, g, 255)
        m = np.array(tmp, dtype=bool)
        if lat_range:
            _, y_max = lonlat_to_px(0, lat_range[0])
            _, y_min = lonlat_to_px(0, lat_range[1])
            ys = np.arange(MAP_H)[:, None]
            m &= (ys >= int(y_min)) & (ys <= int(y_max))
        if lon_range:
            x_min, _ = lonlat_to_px(lon_range[0], 0)
            x_max, _ = lonlat_to_px(lon_range[1], 0)
            xs = np.arange(MAP_W)[None, :]
            m &= (xs >= int(x_min)) & (xs <= int(x_max))
        return m

    arr = np.array(img, dtype=np.int32)

    m_sakh = apply_clipped_override(sakhalin_geoms, lat_range=(45.0, 50.0))
    if m_sakh is not None:
        arr[m_sakh] = jap_idx

    m_schles = apply_clipped_override(schleswig_geoms, lat_range=(54.5, 55.38), lon_range=(8.0, 10.1))
    if m_schles is not None:
        arr[m_schles] = ger_idx

    m_thrace = apply_clipped_override(thrace_geoms, lon_range=(24.75, 27.0))
    if m_thrace is not None:
        arr[m_thrace] = bul_idx

    # Maroko Spanyol 1914 (hanya zona utara di mulut Laut Tengah: Larache -> Pegunungan Rif -> Muara Sungai Moulouya)
    fra_idx = cid_to_idx["FRA"]
    morocco_poly_lonlat = [
        (-6.60, 35.02),
        (-5.85, 34.92),
        (-5.45, 34.85),
        (-4.95, 34.76),
        (-4.40, 34.78),
        (-3.65, 34.82),
        (-2.95, 34.86),
        (-2.33, 35.12),
        (-2.33, 36.20),
        (-6.60, 36.20),
    ]
    rif_img = Image.new("L", (MAP_W, MAP_H), 0)
    rd = ImageDraw.Draw(rif_img)
    rd.polygon([lonlat_to_px(lo, la) for lo, la in morocco_poly_lonlat], fill=255)
    # Hanya terapkan pada daratan milik Maroko Prancis (bukan laut dan bukan Aljazair)
    # Batas Aljazair-Maroko di utara berada sekitar bujur -2.2
    m_rif_north = np.array(rif_img, dtype=bool) & (arr == fra_idx)
    arr[m_rif_north] = spa_idx

    # Enklave Kiautschou Bay (koloni Jerman di Shandong 1914)
    kx, ky = lonlat_to_px(120.4, 36.1)
    yy, xx = np.ogrid[:MAP_H, :MAP_W]
    k_mask = ((xx - kx) ** 2 + (yy - ky) ** 2 <= 18) & (arr > 0)
    arr[k_mask] = ger_idx

    # Hanya tampilkan danau-danau raksasa ikonik (Laut Kaspia sudah di-carve di admin_0);
    # hilangkan danau kecil/menengah agar region tidak bolong-bolong di tengah.
    major_lakes = {
        "North Aral Sea", "South Aral Sea", "Lake Victoria", "Lake Baikal",
        "Lake Superior", "Lake Michigan", "Lake Huron", "Lake Erie", "Lake Ontario"
    }
    lake_img = Image.new("L", (MAP_W, MAP_H), 0)
    ld = ImageDraw.Draw(lake_img)
    with open(GEO_LAKES, "r", encoding="utf-8") as f:
        for feat in json.load(f)["features"]:
            lname = feat["properties"].get("name") or ""
            if lname in major_lakes:
                draw_geom(ld, feat["geometry"], 255)
    arr[np.array(lake_img, dtype=bool)] = 0

    _, ant_y = lonlat_to_px(0, -56.0)
    arr[int(ant_y):, :] = 0

    return arr, country_ids, cid_to_idx


def assign_provinces_within_country_borders(provinces, country_grid, country_ids, cid_to_idx):
    print("[2/5] Subdividing each 1914 empire strictly inside its real-world borders...")
    prov_grid = np.full((MAP_H, MAP_W), -1, dtype=np.int32)

    # Kelompokkan anchor provinsi per negara pemiliknya
    provs_by_cid = {}
    for idx, p in enumerate(provinces):
        provs_by_cid.setdefault(p["owner_id"], []).append((idx, p))

    for cid, plist in provs_by_cid.items():
        c_idx = cid_to_idx[cid]
        mask = (country_grid == c_idx)
        ys, xs = np.nonzero(mask)
        if len(xs) == 0:
            continue

        seed_coords = []
        seed_prov_idx = []
        for idx, p in plist:
            pts = [(p["lon"], p["lat"])] + [(s[1], s[0]) for s in p["sub_seeds"]]
            for lon, lat in pts:
                seed_coords.append((lon, lat))
                seed_prov_idx.append(idx)

        seed_coords = np.array(seed_coords, dtype=np.float32)
        seed_prov_idx = np.array(seed_prov_idx, dtype=np.int32)

        lons = LON_MIN + (xs.astype(np.float32) / (MAP_W - 1)) * (LON_MAX - LON_MIN)
        lats = LAT_MAX - (ys.astype(np.float32) / (MAP_H - 1)) * (LAT_MAX - LAT_MIN)

        def warp_coords(lo, la):
            wl = (
                0.28 * np.sin(la * 0.50 + lo * 0.25)
                + 0.13 * np.cos(la * 1.20 - lo * 0.70)
                + 0.05 * np.sin(la * 2.50 + lo * 1.80)
            )
            wa = (
                0.24 * np.cos(lo * 0.45 - la * 0.30)
                + 0.11 * np.sin(lo * 1.10 + la * 0.75)
                + 0.04 * np.cos(lo * 2.30 - la * 1.90)
            )
            return lo + wl, la + wa

        s_lons, s_lats = warp_coords(seed_coords[:, 0][None, :], seed_coords[:, 1][None, :])

        chunk_size = 50000
        for start in range(0, len(xs), chunk_size):
            end = min(start + chunk_size, len(xs))
            c_lons, c_lats = warp_coords(lons[start:end, None], lats[start:end, None])
            cos_mid = np.cos(np.deg2rad((c_lats + s_lats) * 0.5))
            dlon = (c_lons - s_lons) * cos_mid
            dlat = (c_lats - s_lats)
            dist2 = dlon * dlon + dlat * dlat
            best = np.argmin(dist2, axis=1)
            prov_grid[ys[start:end], xs[start:end]] = seed_prov_idx[best]

    return prov_grid


def assign_unique_rgb_colors(provinces):
    used = {(0, 0, 0)}
    colors = []
    for i in range(len(provinces)):
        h = ((i + 1) * 2654435761) & 0xFFFFFF
        r = (h >> 16) & 0xFF
        g = (h >> 8) & 0xFF
        b = h & 0xFF
        while (r, g, b) in used or (r + g + b) < 30:
            h = (h + 1013904223) & 0xFFFFFF
            r = (h >> 16) & 0xFF
            g = (h >> 8) & 0xFF
            b = h & 0xFF
        used.add((r, g, b))
        colors.append((r, g, b))
        provinces[i]["rgb_color"] = [int(r), int(g), int(b)]
    return np.array(colors, dtype=np.uint8)


def extract_adjacencies_and_centroids(provinces, prov_grid):
    print("[3/5] Extracting pixel-exact province adjacencies & centroids...")
    adj = [set() for _ in range(len(provinces))]

    left = prov_grid[:, :-1]
    right = prov_grid[:, 1:]
    mask_h = (left >= 0) & (right >= 0) & (left != right)
    if np.any(mask_h):
        for a, b in np.unique(np.stack([left[mask_h], right[mask_h]], axis=1), axis=0):
            adj[a].add(int(b))
            adj[b].add(int(a))

    top = prov_grid[:-1, :]
    bot = prov_grid[1:, :]
    mask_v = (top >= 0) & (bot >= 0) & (top != bot)
    if np.any(mask_v):
        for a, b in np.unique(np.stack([top[mask_v], bot[mask_v]], axis=1), axis=0):
            adj[a].add(int(b))
            adj[b].add(int(a))

    for i, p in enumerate(provinces):
        ys, xs = np.nonzero(prov_grid == i)
        if len(xs) > 0:
            # Pilih piksel daratan terdekat dengan rata-rata agar pusat tidak jatuh di laut pada pulau bercabang
            mx, my = float(np.mean(xs)), float(np.mean(ys))
            d2 = (xs - mx) ** 2 + (ys - my) ** 2
            best = int(np.argmin(d2))
            cx, cy = int(xs[best]), int(ys[best])
        else:
            px, py = lonlat_to_px(p["lon"], p["lat"])
            cx, cy = int(px), int(py)
        p["center_px"] = [cx, cy]
        p["adjacent_provinces"] = sorted([provinces[j]["id"] for j in adj[i]])
        p["sea_adjacent_provinces"] = []


def add_sea_lanes(provinces):
    prov_map = {p["id"]: p for p in provinces}
    lanes = [
        ("sl_channel", "london", "picardy", "English Channel Crossing"),
        ("sl_irish_sea", "wessex", "ireland", "Irish Sea Crossing"),
        ("sl_north_sea", "scotland", "bergen", "North Sea Crossing"),
        ("sl_kattegat", "zealand", "svealand", "Øresund & Kattegat"),
        ("sl_skagerrak", "zealand", "christiania", "Skagerrak Route"),
        ("sl_iceland", "scotland", "iceland", "North Atlantic - Iceland"),
        ("sl_greenland", "iceland", "greenland", "Denmark Strait"),
        ("sl_labrador", "greenland", "newfoundland", "Labrador Sea"),
        ("sl_atlantic_north", "ireland", "newfoundland", "North Atlantic Express"),
        ("sl_atlantic_us", "wessex", "mid_atlantic", "Transatlantic Liner Route"),
        ("sl_atlantic_fra", "brittany", "new_england", "Brest - Boston Route"),
        ("sl_gibraltar", "andalusia", "spanish_morocco", "Strait of Gibraltar"),
        ("sl_med_west", "provence", "algiers", "Western Mediterranean"),
        ("sl_tyrrhenian", "lazio", "tunisia", "Sicily - Tunisia Strait"),
        ("sl_adriatic", "campania", "dalmatia", "Adriatic Crossing"),
        ("sl_ionian", "campania", "attica", "Ionian Route"),
        ("sl_aegean", "attica", "hudavendigar", "Aegean Crossing"),
        ("sl_bosphorus", "constantinople", "crimea", "Black Sea Route"),
        ("sl_suez_med", "crete", "cairo", "Eastern Mediterranean"),
        ("sl_red_sea", "cairo", "aden", "Suez - Red Sea Corridor"),
        ("sl_arabian_sea", "aden", "bombay", "Arabian Sea Route"),
        ("sl_bay_bengal", "madras", "burma", "Bay of Bengal"),
        ("sl_ceylon", "madras", "ceylon", "Palk Strait"),
        ("sl_malacca", "malaya", "sumatra", "Strait of Malacca"),
        ("sl_sunda", "sumatra", "java", "Sunda Strait"),
        ("sl_java_borneo", "java", "borneo_dutch", "Java Sea"),
        ("sl_south_china", "malaya", "cochinchina", "South China Sea"),
        ("sl_hk_luzon", "hong_kong", "luzon", "Luzon Strait"),
        ("sl_taiwan_strait", "zhejiang", "taiwan", "Formosa Strait"),
        ("sl_east_china", "jiangsu", "kyushu", "East China Sea"),
        ("sl_korea_strait", "chosen", "kyushu", "Korea Strait"),
        ("sl_tsugaru", "kanto", "hokkaido", "Tsugaru Strait"),
        ("sl_pacific_mid", "kanto", "hawaii", "North Pacific"),
        ("sl_pacific_us", "hawaii", "california", "Pacific - US Route"),
        ("sl_panama_pac", "panama_canal", "quito", "Panama Pacific Approach"),
        ("sl_caribbean", "cuba", "jamaica_bahamas", "Caribbean Sea"),
        ("sl_carib_south", "jamaica_bahamas", "caracas", "Lesser Antilles Route"),
        ("sl_florida", "deep_south", "cuba", "Florida Strait"),
        ("sl_south_atl", "senegal", "bahia", "Mid-Atlantic Crossing"),
        ("sl_cape_argentina", "cape_colony", "buenos_aires", "South Atlantic Route"),
        ("sl_indian_cape", "cape_colony", "madagascar", "Mozambique Channel"),
        ("sl_indian_aus", "ceylon", "western_australia", "Indian Ocean Route"),
        ("sl_tasman", "new_south_wales", "north_island", "Tasman Sea"),
        ("sl_nz_strait", "north_island", "south_island", "Cook Strait"),
        ("sl_torres", "queensland", "papua", "Torres Strait"),
        ("sl_new_guinea_phi", "celebes", "mindanao", "Celebes Sea")
    ]

    valid_lanes = []
    for lid, a, b, lname in lanes:
        if a in prov_map and b in prov_map:
            valid_lanes.append({
                "id": lid,
                "from_province_id": a,
                "to_province_id": b,
                "name": lname
            })
            if b not in prov_map[a]["sea_adjacent_provinces"]:
                prov_map[a]["sea_adjacent_provinces"].append(b)
            if a not in prov_map[b]["sea_adjacent_provinces"]:
                prov_map[b]["sea_adjacent_provinces"].append(a)
    return valid_lanes


def render_maps(provinces, prov_grid, country_grid, palette):
    print("[4/5] Rendering ProvinceMap.png (lossless RGB lookup)...")
    full_palette = np.vstack([np.array([[0, 0, 0]], dtype=np.uint8), palette])
    prov_rgb = full_palette[prov_grid + 1]
    Image.fromarray(prov_rgb, mode="RGB").save(OUT_PROVINCE_MAP, compress_level=6)

    print("[5/5] Rendering VisualMap.png (Vintage 1914 Military Paper with crisp Empire Borders)...")
    y_grad = np.linspace(0.0, 1.0, MAP_H, dtype=np.float32)[:, None]
    vis = np.zeros((MAP_H, MAP_W, 3), dtype=np.float32)
    vis[:, :, 0] = (190 - 14 * np.abs(y_grad - 0.45)).astype(np.float32)
    vis[:, :, 1] = (202 - 12 * np.abs(y_grad - 0.45)).astype(np.float32)
    vis[:, :, 2] = (192 - 10 * np.abs(y_grad - 0.45)).astype(np.float32)

    land_bool = prov_grid >= 0
    land_img = Image.fromarray((land_bool.astype(np.uint8) * 255), mode="L")
    halo = np.array(land_img.filter(ImageFilter.GaussianBlur(radius=8)), dtype=np.float32) / 255.0
    halo_ocean = np.where(~land_bool, halo, 0.0)
    vis[:, :, 0] = vis[:, :, 0] * (1.0 - 0.16 * halo_ocean) + 225.0 * (0.16 * halo_ocean)
    vis[:, :, 1] = vis[:, :, 1] * (1.0 - 0.16 * halo_ocean) + 224.0 * (0.16 * halo_ocean)
    vis[:, :, 2] = vis[:, :, 2] * (1.0 - 0.16 * halo_ocean) + 206.0 * (0.16 * halo_ocean)

    terrain_rgb = {
        "Plains": (228, 220, 194),
        "Forest": (204, 212, 178),
        "Hills": (214, 200, 170),
        "Mountains": (188, 170, 144),
        "Desert": (236, 222, 182),
        "Jungle": (190, 206, 166),
        "Tundra": (220, 224, 218),
    }
    terr_lut = np.zeros((len(provinces) + 1, 3), dtype=np.float32)
    for i, p in enumerate(provinces):
        terr_lut[i + 1] = terrain_rgb.get(p["terrain"], (222, 214, 186))

    land_col = terr_lut[prov_grid + 1]
    vis = np.where(land_bool[:, :, None], land_col, vis)

    rng = np.random.default_rng(1914)
    grain = rng.normal(0.0, 3.8, size=(MAP_H, MAP_W, 1)).astype(np.float32)
    vis = np.clip(vis + grain, 0, 255)

    # Deteksi garis batas provinsi (tipis), batas negara 1914 (tebal), dan garis pantai (gelap)
    prov_edge = np.zeros((MAP_H, MAP_W), dtype=bool)
    prov_edge[:, :-1] |= prov_grid[:, :-1] != prov_grid[:, 1:]
    prov_edge[:-1, :] |= prov_grid[:-1, :] != prov_grid[1:, :]

    country_edge = np.zeros((MAP_H, MAP_W), dtype=bool)
    country_edge[:, :-1] |= (country_grid[:, :-1] != country_grid[:, 1:]) & (country_grid[:, :-1] > 0) & (country_grid[:, 1:] > 0)
    country_edge[:-1, :] |= (country_grid[:-1, :] != country_grid[1:, :]) & (country_grid[:-1, :] > 0) & (country_grid[1:, :] > 0)
    # Tebalkan batas negara 1px tambahan agar garis batas antarnegara era 1914 sangat tegas
    country_thick = country_edge | np.roll(country_edge, 1, axis=0) | np.roll(country_edge, 1, axis=1)

    coast_edge = prov_edge & (
        (~land_bool)
        | np.roll(~land_bool, 1, axis=0)
        | np.roll(~land_bool, -1, axis=0)
        | np.roll(~land_bool, 1, axis=1)
        | np.roll(~land_bool, -1, axis=1)
    )
    internal_prov_edge = prov_edge & ~coast_edge & ~country_thick

    vis[internal_prov_edge] = vis[internal_prov_edge] * 0.62 + np.array([70, 56, 44], dtype=np.float32) * 0.38
    vis[country_thick] = np.array([28, 21, 16], dtype=np.float32)
    vis[coast_edge] = np.array([34, 26, 20], dtype=np.float32)

    vis_img = Image.fromarray(vis.astype(np.uint8), mode="RGB")
    draw = ImageDraw.Draw(vis_img)

    # Garis koordinat vintage tipis
    for lon in range(-165, 180, 15):
        x, _ = lonlat_to_px(lon, 0)
        draw.line([(x, 0), (x, MAP_H)], fill=(140, 134, 118), width=1)
    for lat in range(-45, 75, 15):
        _, y = lonlat_to_px(0, lat)
        draw.line([(0, y), (MAP_W, y)], fill=(140, 134, 118), width=1)

    vis_img.save(OUT_VISUAL_MAP, compress_level=6)


def main():
    provinces = build_1914_provinces()
    assert len(provinces) >= 250, f"Expected >=250 provinces, got {len(provinces)}"

    country_grid, country_ids, cid_to_idx = rasterize_1914_country_grid(provinces)
    prov_grid = assign_provinces_within_country_borders(provinces, country_grid, country_ids, cid_to_idx)
    palette = assign_unique_rgb_colors(provinces)
    extract_adjacencies_and_centroids(provinces, prov_grid)
    sea_lanes = add_sea_lanes(provinces)
    render_maps(provinces, prov_grid, country_grid, palette)

    json_provinces = []
    for p in provinces:
        json_provinces.append({
            "id": p["id"],
            "name": p["name"],
            "continent": p["continent"],
            "owner_id": p["owner_id"],
            "terrain": p["terrain"],
            "economy": p["economy"],
            "manpower": p["manpower"],
            "starting_garrison": p["starting_garrison"],
            "is_coastal": p["is_coastal"],
            "is_capital": p["is_capital"],
            "rgb_color": p["rgb_color"],
            "center_px": p["center_px"],
            "adjacent_provinces": p["adjacent_provinces"],
            "sea_adjacent_provinces": p["sea_adjacent_provinces"]
        })

    payload = {
        "schema_version": "1.0",
        "map_width": MAP_W,
        "map_height": MAP_H,
        "total_provinces": len(json_provinces),
        "provinces": json_provinces,
        "sea_lanes": sea_lanes
    }
    with open(OUT_PROVINCES_JSON, "w", encoding="utf-8") as f:
        json.dump(payload, f, indent=2, ensure_ascii=False)

    print(f"DONE: {len(json_provinces)} provinces, {len(sea_lanes)} sea lanes written with accurate 1914 borders.")


if __name__ == "__main__":
    main()
