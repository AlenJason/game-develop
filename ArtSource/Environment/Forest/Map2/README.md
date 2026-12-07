# Map 2 AI props (Docs/_plans/map2-art-redraw.md, Phase 3–4)

Sinh bằng Figma `generate_image` (model gpt-image-2.5-flare), file "Breakout Isle – Map 2 AI props".
Mỗi thư mục: `raw.png` (ảnh gốc, nền trong suốt) + `prompt-used.txt`. Xuất sprite:

    python3 Tools/export_map2_ai_props.py ArtSource/Environment/Forest/Map2/trees/raw.png pine_tree swamp_tree dead_tree log_pile swamp_log supply_crates water_barrels
    python3 Tools/export_map2_ai_props.py ArtSource/Environment/Forest/Map2/buildings_a/raw.png command_tent ranger_office woodcutter_cabin fishing_hut
    python3 Tools/export_map2_ai_props.py ArtSource/Environment/Forest/Map2/buildings_b/raw.png generator_shed swamp_watchtower big_generator
    python3 Tools/export_map2_ai_props.py ArtSource/Environment/Forest/Map2/interior/raw.png camp_cot map_table ranger_desk - - supply_shelf weapon_rack wood_stove
    python3 Tools/export_map2_ai_props.py ArtSource/Environment/Forest/Map2/cabinet/raw.png ranger_cabinet_closed ranger_cabinet_open --same-scale

`interior/raw.png` cũng có một cặp tủ (ô 4–5) nhưng hai trạng thái không khớp nhau, nên tủ lấy từ `cabinet/raw.png`.
