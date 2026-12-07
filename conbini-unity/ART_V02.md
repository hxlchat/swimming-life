# Conbini V0.2 art test

Sources: Kenney Mini Shop (Mini Market fallback), Mini Characters, Food Kit, UI Pack and Interface Sounds. All asset packs CC0 1.0; the workflow records the actual archive source for each. See https://kenney.nl/support and https://creativecommons.org/publicdomain/zero/1.0/.

Existing economy, capacity, prices, unlocks, worker, collision footprints, customer route/queue and saves are intentionally retained. Model imports are normalized to the existing fixture footprints. Baskets and carts are static entrance decorations; interactive use/return is not added. Customer count is unchanged; the importer permits up to eleven customer variants. Checkout, restocking, pickup and upgrades trigger audio; mute is saved independently. URP MSAA and ambient/directional lighting improved. UI uses CC0 button textures and custom HUD layout.

Build checks: required fixture prefabs, product meshes, imported audio and UI textures, and existing economy smoke test must pass. Browser play, stock visibility, character facing, lighting and FPS require manual regression after build. Old V0.1 and V0.1.1 deployed sites are preserved. The V0.2 source branch is unity-art-v02, with integration to unity-rebuild for CI.
