# PREFIX-01 move and owner handoff

The safe Dev pass moved 127 payloads and their existing metadata. The table includes all moves, including the first three formerly listed only in the Dev integration record. The last two moves cover the focus icon and the editor-only Flood Impact validator. The validator retains its original GUID and menu entry. Its class now matches its prefixed filename.

A prior incremental Unity refresh resolved the first 125 GUIDs. The final paths and metadata were checked on disk. A clean Unity import and opening the renamed validator from its menu remain merge-candidate checks.

## Completed moves

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/Info_icon_red.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_Info_icon_red.png | ad985511c77a24f0981437c5e5de098e |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/black_building_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_black_building_icon.png | 1bab6c65baf874159a496b888c4a8b65 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/bluestar_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_bluestar_icon.png | b525c37e0678b402d8d9c16cef1ea337 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/camera_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_camera_icon.png | 93aefb676964e40439af24e08b3137e6 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/chip_Icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_chip_Icon.png | 3b05d343cc0a041228905f15c3b616e7 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/close_left_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_close_left_icon.png | 7c7cc21b267e84675bf73bf2eaa1dae9 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/grid_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_grid_icon.png | 09a0a17c82a694a468969912b60529de |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/home_grey_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_home_grey_icon.png | e270f977def9844618da4ddcd36dabc0 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/home_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_home_icon.png | 14f52f48d7b524134a56b87525dbf144 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/star_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_star_icon.png | 3a9755d751b2242ae84683239ed5ddc3 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/starborder_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_starborder_icon.png | 191be468a68f04bdd9396b3c828d1f18 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/starwhiteborder_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_starwhiteborder_icon.png | 1b88eda401a8e45579be97c4720b28e2 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/up_arrow_blue.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_up_arrow_blue.png | cf494f355918b4efd968f04bd5927897 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/up_arrow_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_up_arrow_icon.png | 4af5704af94014021b9b470bcb2dc695 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/whitestar_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_whitestar_icon.png | 1c3c8a93e34834197aff4a17a0e23ce8 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/zoom_out_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_zoom_out_icon.png | 7d3c9febc717a4ec4932329dfa0315d7 |
| Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/sky_bg_01.png | Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/Dev_sky_bg_01.png | cee1ba75e8af54aff8335fb663f3f726 |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/02_PurpleFrame.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_02_PurpleFrame.png | d0c6c037435fd4b11aa8e7ddbfbbd049 |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/02_whiteBorder.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_02_whiteBorder.png | 0040ad7f84c904eb58ac6ca0c54abd4e |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/03_DarkPurperFrame-export.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_03_DarkPurperFrame-export.png | 5ad114070b8db4b33a42f2f5d28668a8 |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/03_lightPurperFrame.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_03_lightPurperFrame.png | 45fac02944b53428a8b201d93838d20b |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/04_RedFrame.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_04_RedFrame.png | f4ae53496bb5b4c578c38c8aeb05aeaa |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/Panel_01.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_Panel_01.png | af796626b51a744b0b251d43a7d456e8 |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/Panel_02.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_Panel_02.png | 3c1f24a9c7abd48b2a53e227dc307cdd |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/UI_Flat_Frame_navyblue-export.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_UI_Flat_Frame_navyblue-export.png | b46f44cbbcc01414eaea2d1f90fca41f |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/WhiteSeparator.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_WhiteSeparator.png | bf49261ebdd5c4cbf9a017ad02b62ab0 |
| Assets/Dev/Sprites/UI_Sprites/UI_panels/navy_blue_Frame.png | Assets/Dev/Sprites/UI_Sprites/UI_panels/Dev_navy_blue_Frame.png | 5248be8be10454c5e9f3604397760fe4 |
| Assets/Dev/Tilemaps/Terrain/building_tile_1 1.png | Assets/Dev/Tilemaps/Terrain/Dev_building_tile_1 1.png | 61457040cc0734b0c87c5ce871a7ebac |
| Assets/Dev/Tilemaps/Terrain/building_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_building_tile_1.png | 6a6fc9858595c4345b719863b5ebc03c |
| Assets/Dev/Tilemaps/Terrain/grass_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_grass_tile_1.png | dffaa3264b71a483cae9f855cdf0b987 |
| Assets/Dev/Tilemaps/Terrain/road_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_road_tile_1.png | ac42779f0296349c5be6c526477f17e2 |
| Assets/Dev/Tilemaps/Terrain/water_tile_03.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_03.png | 4ed16fa66cebb4cb59ffc78ec8c7a902 |
| Assets/Dev/Tilemaps/Terrain/water_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_1.png | a8b54896af9164c70b025212812e25bc |
| Assets/Dev/Tilemaps/Terrain/water_tile_2.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_2.png | c5a44e05b31cd4316b71087f86d23391 |
| Assets/Dev/Tilemaps/Terrain/water_tile_3.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_3.png | 027083849fbec4d92b63d059fe8c07df |
| Assets/Dev/Tilemaps/Terrain/water_tile_4.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_4.png | 5c82892c246704ecab3710075059c53b |

GUID-referenced single-sprite images: preserved metadata and file bytes; no literal stem consumers found outside the archive. Unity reimport and name-dependent runtime behavior remain unverified.

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/FIX_Models/tempIsoFiles/icp_u423/Buildings/network_tower.png | Assets/Dev/FIX_Models/tempIsoFiles/icp_u423/Buildings/Dev_network_tower.png | 984ce4b18bfef434881def49d974e4c6 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/cursor_01.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_cursor_01.png | 86830ec940b094259b18e378b36e1859 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_03.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_03.png | f4fd5f719b253406b8c546a47988421c |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_04.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_04.png | 3ae481b0947284ba58576f802cbffa7c |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_05.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_05.png | 6ff43249df8d5440eb10b22796652832 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_06.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_06.png | dc2e26697fcd94b2180c61e995726cdc |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_07.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_07.png | 55f37d5b6a6764f0d8f7a1eb75ceecb6 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_01.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_01.png | 4feed83a0f2df42fa95d7440f4b978b7 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_02.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_02.png | 105d6b0384b1447f291374f91c92e3fd |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_03.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_03.png | ee621ad7537164c3284c3517e20be956 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_04.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_04.png | 8152dee2934a74cedb2e2b3273ac2db7 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_05.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_05.png | 20f1ee7e161d54d6ea04d4271af6d1a6 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_06.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_06.png | f556d2853567747ea9f6fd833c87c6c7 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_07.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_07.png | dd544f52264dd4edabacad8f645de8f6 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning02_08.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning02_08.png | e45c8f3f6ee2d4087a144f851568cb71 |
| Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/sky_bg_02.png | Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/Dev_sky_bg_02.png | f99a88599a90c46b4a8fe81b78f726d7 |
| Assets/Dev/Tilemaps/Buildings/Buildings/shelter_bldg_1.jpg | Assets/Dev/Tilemaps/Buildings/Buildings/Dev_shelter_bldg_1.jpg | 875330406bf2d4917b43eff6c75b4ced |
| Assets/Dev/Tilemaps/Terrain/Building_tile_01.png | Assets/Dev/Tilemaps/Terrain/Dev_Building_tile_01.png | 6ca5c675dca7b4c6fb1c5205b567da4f |
| Assets/Dev/Tilemaps/Terrain/GrassTopFace_01.png | Assets/Dev/Tilemaps/Terrain/Dev_GrassTopFace_01.png | 9abb1667fc0a1497abc2b3f4b782b417 |
| Assets/Dev/Tilemaps/Terrain/Grass_tile_01.png | Assets/Dev/Tilemaps/Terrain/Dev_Grass_tile_01.png | c55b2d22a6b784947a43108ff0f01d62 |
| Assets/Dev/Tilemaps/Terrain/Road_tile_01.png | Assets/Dev/Tilemaps/Terrain/Dev_Road_tile_01.png | 6297c26119f614cfdb8656ae7e274255 |
| Assets/Dev/Tilemaps/Terrain/building_32x32_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_building_32x32_tile_1.png | 04a9766dc8da1459f9a617a703422860 |
| Assets/Dev/Tilemaps/Terrain/grass_32x32_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_grass_32x32_tile_1.png | 877419d01973848689cc9e2f94752af5 |
| Assets/Dev/Tilemaps/Terrain/road_32x32_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_road_32x32_tile_1.png | f09555c1c077746128a7212121c80265 |
| Assets/Dev/Tilemaps/Terrain/water_32x32_tile_1.png | Assets/Dev/Tilemaps/Terrain/Dev_water_32x32_tile_1.png | bfe084acd5501418ba0c5c89b05562bd |
| Assets/Dev/Tilemaps/Terrain/water_tile_01.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_01.png | 1c92b67df6246406e9790560ab7feb5c |
| Assets/Dev/Tilemaps/Terrain/water_tile_02.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_02.png | 24f9e9a0fdebf40f5a9221013eb9ed8f |
| Assets/Dev/Tilemaps/Terrain/water_tile_04.png | Assets/Dev/Tilemaps/Terrain/Dev_water_tile_04.png | c413eba3e42894ebcb34d8b20c31ca99 |

Additional non-code assets, no non-archive literal stem references:

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Ash_dev/dev_video/ExampleVideo.mp4 | Assets/Dev/Ash_dev/dev_video/Dev_ExampleVideo.mp4 | eebea4fba327e4e4383dc2cefd6a2606 |
| Assets/Dev/Dev_Shelter/ShelterSystemRefactor.md | Assets/Dev/Dev_Shelter/Dev_ShelterSystemRefactor.md | af2e1874dc2fa41cfb1f626084dde9a6 |

Plain C# type containers moved without changing declared types; no filename-path consumers found outside archive. Compilation remains to be verified.

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Dev_Shelter/Scripts/ShelterTypes.cs | Assets/Dev/Dev_Shelter/Scripts/Dev_ShelterTypes.cs | 1fc17543f5a9f46bc9d0dcb5a36f6bb0 |
| Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs | Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/Dev_TileOutlineRequest.cs | bc93a70215274715a0589fb4105308b1 |
| Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs | Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/Dev_ZoneBoundaryEdge.cs | 8ed4a6e41143419db6c8ed0bd762ffb2 |
| Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs | Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/Dev_ZoneRiskOutlineRequest.cs | b98a07918d8447dbac78a919ca698c89 |

Single-sprite assets with no literal filename consumers outside the archive. Similar stems refer to other objects; GUID consumers remain unchanged. Unity reimport remains unverified.

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/evac_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_evac_icon.png | 83d53dd441a504c65a093a5cb0a31a55 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_01.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_01.png | 8902392c1ae3d49b4870255e078c60e8 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_02.png | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_02.png | 3ed5a836a031a48bbb948c76dca0bfab |
| Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Tree_01.png | Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Dev_Tree_01.png | b71e2a9723290464e8cc889f8010eafc |
| Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Trees_02.png | Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Dev_Trees_02.png | 6d6dd8b1f329b4702b15457baa40f324 |
| Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/minimap.png | Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/Dev_minimap.png | 998cae310a0724d9e85ea28be73330e7 |

Documentation files without filename references outside the archive:

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Ash_dev/ReadME.md | Assets/Dev/Ash_dev/Dev_ReadME.md | 5da9217a779324457adab352e204f81a |
| Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierSystem.md | Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/Dev_BarrierSystem.md | 891a4c79eb844490ba76071cdfecbc65 |
| Assets/Dev/Dev_Shelter/Shelter.md | Assets/Dev/Dev_Shelter/Dev_Shelter.md | 25fd09c17c3214a8f9c210028c96b110 |

Serialized non-code assets with no literal filename-path references outside the archive; preserved bytes, internal object names and GUIDs. Unity reimport remains unverified.

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Ash_dev/ash_prefabs/PF_RiskWarningMarker.prefab | Assets/Dev/Ash_dev/ash_prefabs/Dev_PF_RiskWarningMarker.prefab | f4150b396b2f74df6b71c299a2e09960 |
| Assets/Dev/Ash_dev/ash_prefabs/PF_ShelterGhost.prefab | Assets/Dev/Ash_dev/ash_prefabs/Dev_PF_ShelterGhost.prefab | e27f8afff86aa4915bfdb3442cc05511 |
| Assets/Dev/Ash_dev/ash_prefabs/PlacedShelter_Prefab.prefab | Assets/Dev/Ash_dev/ash_prefabs/Dev_PlacedShelter_Prefab.prefab | 2ca388da8c7a44483904f2e22cd340e9 |
| Assets/Dev/Ash_dev/ash_prefabs/ZoneLineMaterial.mat | Assets/Dev/Ash_dev/ash_prefabs/Dev_ZoneLineMaterial.mat | 5c951169c35ea49eab614112f3848aa0 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/LightningStrike.anim | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_LightningStrike.anim | 7fd03561ad2514448818a386068bbce8 |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Lightning_01.controller | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_01/Dev_Lightning_01.controller | 7bd721eac9a06495c86b68aba00cb1ed |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning_02.anim | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning_02.anim | 95909ca9696ab41579add60892eb7b0e |
| Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Lightning_02.controller | Assets/Dev/Sprites/UI_Sprites/UI_Lightning_Sprites/Lightning_02/Dev_Lightning_02.controller | 971fe5ee53eaa41a898117505e51db1e |
| Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Tree_01.asset | Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Dev_Tree_01.asset | 7a4d11120bb724c89ac9855c66ef967e |
| Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Trees_02.asset | Assets/Dev/Sprites/UI_Sprites/UI_Tree_Sprites/Dev_Trees_02.asset | 6778ab2a714a84d5da737316fa873754 |

Plain C# class files with declarations unchanged and no filename-path consumers outside archive; compile remains unverified.

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Dev_BarrierSystem/AutomatedTesting/EditMode/Editor/BarrierPlacementStateTests.cs | Assets/Dev/Dev_BarrierSystem/AutomatedTesting/EditMode/Editor/Dev_BarrierPlacementStateTests.cs | da7473ceeba8e43fd994feef3f6f9fd8 |
| Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementState.cs | Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/Dev_BarrierPlacementState.cs | f32ddedf195c64b70aa9426dcfe36e7a |
| Assets/Dev/Dev_CommunicationSystem/CommunicationInputController.cs | Assets/Dev/Dev_CommunicationSystem/Dev_CommunicationInputController.cs | 6e587df9dddf410d8cd840641f727805 |
| Assets/Dev/Dev_CommunicationSystem/CommunicationPresentation.cs | Assets/Dev/Dev_CommunicationSystem/Dev_CommunicationPresentation.cs | 85d331ce537b48beacb8733564757dd7 |
| Assets/Dev/Dev_CommunicationSystem/CommunicationState.cs | Assets/Dev/Dev_CommunicationSystem/Dev_CommunicationState.cs | dff76e34aeb941b1a54bafcfc8f7d50a |
| Assets/Dev/Dev_CommunicationSystem/CommunicationTowerGenerator.cs | Assets/Dev/Dev_CommunicationSystem/Dev_CommunicationTowerGenerator.cs | 0868b4c9a38b43f7996dc89a6408c407 |
| Assets/Dev/Dev_CommunicationSystem/CommunicationTowerVisuals.cs | Assets/Dev/Dev_CommunicationSystem/Dev_CommunicationTowerVisuals.cs | 9679c72192ee41ff8d205110273504cf |
| Assets/Dev/Dev_EvacuationSystem/EvacuationInputController.cs | Assets/Dev/Dev_EvacuationSystem/Dev_EvacuationInputController.cs | 2487cf50f1e44502b86ccf421e427213 |
| Assets/Dev/Dev_EvacuationSystem/EvacuationPathfinder.cs | Assets/Dev/Dev_EvacuationSystem/Dev_EvacuationPathfinder.cs | 0e99c2a7e80f46e382fce810ae11bc6c |
| Assets/Dev/Dev_EvacuationSystem/EvacuationPresentation.cs | Assets/Dev/Dev_EvacuationSystem/Dev_EvacuationPresentation.cs | 092cac043dfc4ed3bb7adf3abdb78a24 |
| Assets/Dev/Dev_EvacuationSystem/EvacuationRouteGenerator.cs | Assets/Dev/Dev_EvacuationSystem/Dev_EvacuationRouteGenerator.cs | 59d548a758c447c48030a5714584f907 |
| Assets/Dev/Dev_Shelter/Scripts/PlacedShelterData.cs | Assets/Dev/Dev_Shelter/Scripts/Dev_PlacedShelterData.cs | 852fc477b3164f98a74640dea80982a7 |
| Assets/Dev/Dev_Shelter/Scripts/ShelterCandidateResolver.cs | Assets/Dev/Dev_Shelter/Scripts/Dev_ShelterCandidateResolver.cs | 3557bfa19e1d14d678822b50421ae428 |
| Assets/Dev/Dev_Shelter/Scripts/ShelterMetrics.cs | Assets/Dev/Dev_Shelter/Scripts/Dev_ShelterMetrics.cs | 9497dc6cdd9314d93a2383b8ffd7034e |
| Assets/Dev/Dev_Shelter/Scripts/ShelterPlacement.cs | Assets/Dev/Dev_Shelter/Scripts/Dev_ShelterPlacement.cs | 2e14b716ba0a9468aa89077c937c7c4d |
| Assets/Dev/Dev_Shelter/Scripts/ShelterState.cs | Assets/Dev/Dev_Shelter/Scripts/Dev_ShelterState.cs | 132cc3e6499ed4e1fa022f7427d67b0f |
| Assets/Dev/Dev_Shelter/Scripts/ShelterTypeDefinition.cs | Assets/Dev/Dev_Shelter/Scripts/Dev_ShelterTypeDefinition.cs | cc8d319141b54ebdb0a69d8b3f5904c3 |
| Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs | Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/Dev_ZoneGeometryTests.cs | 02f53d7561f048cbb67cf4e1a4c951d7 |
| Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs | Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/Dev_ZoneGeometry.cs | 18eba2f7501e47fda3b87a1942aadc81 |
| Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs | Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/Dev_ZoneIndex.cs | 66b8232347064ea7a041790ec4a0483b |
| Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs | Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/Dev_ZoneOutlineRenderer.cs | 72e1e060271494970ae2fc4f63bbe816 |

Additional PR-diff payloads outside pinned selectors; declarations and asset contents unchanged, no filename path consumers outside archive. Compile and import unverified.

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Ash_dev/Pixel_Font/PixelifySans-VariableFont_wght SDF.asset | Assets/Dev/Ash_dev/Pixel_Font/Dev_PixelifySans-VariableFont_wght SDF.asset | 4aad9cb17f68e0643ba82fa5f02fd130 |
| Assets/Dev/Ash_dev/ash_prefabs/LightningPrefabs/LightningStrikePrefab_01.prefab | Assets/Dev/Ash_dev/ash_prefabs/LightningPrefabs/Dev_LightningStrikePrefab_01.prefab | b2a95e1165462413e88df10e0b3f55d0 |
| Assets/Dev/Ash_dev/ash_prefabs/LightningPrefabs/LightningStrikePrefab_02.prefab | Assets/Dev/Ash_dev/ash_prefabs/LightningPrefabs/Dev_LightningStrikePrefab_02.prefab | 49d40a3467d77496ea93f3aa2a90b9f4 |
| Assets/Dev/Dev_EvacuationSystem/EvacuationMitigationCalculator.cs | Assets/Dev/Dev_EvacuationSystem/Dev_EvacuationMitigationCalculator.cs | 2bed4a7cbd2a49e0ba899329a1ba3c29 |
| Assets/Dev/Dev_EvacuationSystem/EvacuationState.cs | Assets/Dev/Dev_EvacuationSystem/Dev_EvacuationState.cs | 9bcce4a81a12447b92aa7624a6433016 |
| Assets/Dev/Dev_ZoneSystem/ZoneSystem.md | Assets/Dev/Dev_ZoneSystem/Dev_ZoneSystem.md | 0a01a76c2e4a4f069d98e50727a84c7d |
| Assets/Dev/Scripts/Flood/Interface/IBarrierProvider.cs | Assets/Dev/Scripts/Flood/Interface/Dev_IBarrierProvider.cs | 5165fb3174b83461c9f66d93b22ae010 |
| Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Utilities/DemoDisplayIdFormatter.cs | Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Utilities/Dev_DemoDisplayIdFormatter.cs | 09db8e62c15846988e9dd1b1084f421e |
| Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/ButtonPopupManipulator.cs | Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/Dev_ButtonPopupManipulator.cs | b14324cd6d3134d108b432d92c52e207 |

Dev navigation setup references updated for plain type files; declarations unchanged. Compile remains unverified.

| Old path | New path | GUID |
| --- | --- | --- |
| Assets/Dev/Dev_UINavigation/Scripts/UIPanelId.cs | Assets/Dev/Dev_UINavigation/Scripts/Dev_UIPanelId.cs | ad0d571b9abb41cca76d2203c8eabaed |
| Assets/Dev/Dev_UINavigation/Scripts/PreparationCardsPanelController.cs | Assets/Dev/Dev_UINavigation/Scripts/Dev_PreparationCardsPanelController.cs | bd59e6628b4e45eaac95f6d25997cb0f |
| Assets/Dev/Dev_UINavigation/Scripts/ExtraInfoPanelController.cs | Assets/Dev/Dev_UINavigation/Scripts/Dev_ExtraInfoPanelController.cs | 8428e5d79b284655b0fbbd1e752c759e |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/AI_Icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_AI_Icon.png | 23eb1cdfe2fdb4076aed80b9798277c3 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/AI_white_Icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_AI_white_Icon.png | b57d3ae0538a74f0ab3319bc106919af |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/Close_icon_01.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_Close_icon_01.png | eddc0942af9ab40aeb80755bdd0f86e9 |
| Assets/Dev/Sprites/UI_Sprites/UI_Icons/focus_icon.png | Assets/Dev/Sprites/UI_Sprites/UI_Icons/Dev_focus_icon.png | 2f7306c5abcf04abc8a21420618fea1e |
| Assets/Dev/Dev_Scripts/Editor/FloodImpactValidationWindow.cs | Assets/Dev/Dev_Scripts/Editor/Dev_FloodImpactValidationWindow.cs | 377df422c0f44005b9ef34245d5b1deb |

## Deferred owner moves

The remaining 111 paths comprise 83 pinned and 28 added candidates. Each row gives the existing path, proposed filename, and a reference or ownership constraint. For path-bound files, update every affected literal and encoded reference in the same change as the move. For scripts, keep the original metadata and assess filename and type migration, serialized bindings, and callers before changing the class. Verify imports and bindings in Unity afterward.

| Current path | Proposed filename | Coordination required |
| --- | --- | --- |
| `Assets/Dev/Ash_dev/Pixel_Font/PixelifySans-VariableFont_wght.ttf` | `Dev_PixelifySans-VariableFont_wght.ttf` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml, UI_Panels_Tooltips/AdvisorBigPanel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml, UI_Panels_Tooltips/AdvisorPanel.uxml, UI_Panels_Tooltips/ScorePanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs` | `Dev_BarrierController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller GameStateSummaryBuilder.cs. |
| `Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPhysicsAdapter.cs` | `Dev_BarrierPhysicsAdapter.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementInput.cs` | `Dev_BarrierPlacementInput.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierVisuals.cs` | `Dev_BarrierVisuals.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_CommunicationSystem/CommunicationController.cs` | `Dev_CommunicationController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller GameStateSummaryBuilder.cs. |
| `Assets/Dev/Dev_CommunicationSystem/CommunicationPanelController.cs` | `Dev_CommunicationPanelController.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_EvacuationSystem/EvacuationController.cs` | `Dev_EvacuationController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller FloodImpactController.cs. |
| `Assets/Dev/Dev_EvacuationSystem/EvacuationRouteTooltipController.cs` | `Dev_EvacuationRouteTooltipController.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_EvacuationSystem/EvacuationRouteVisualizer.cs` | `Dev_EvacuationRouteVisualizer.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_Shelter/Scripts/ShelterController.cs` | `Dev_ShelterController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller FloodImpactController.cs. |
| `Assets/Dev/Dev_Shelter/Scripts/ShelterPlacementInput.cs` | `Dev_ShelterPlacementInput.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_Shelter/Scripts/ShelterPresentation.cs` | `Dev_ShelterPresentation.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_UINavigation/Scripts/UIManager.cs` | `Dev_UIManager.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller GameIntroOutroSequenceController.cs. |
| `Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs` | `Dev_ZoneController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller Dev_FloodImpactValidationWindow.cs. |
| `Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs` | `Dev_ZoneHoverInputController.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs` | `Dev_ZoneOutlineVisibilityController.cs` | Serialized binding in Scenes/PlayableTilemap.unity. |
| `Assets/Dev/Scripts/Flood/FloodDamageCalculator.cs` | `Dev_FloodDamageCalculator.cs` | Caller FloodDamagePanelController.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Flood/FloodDamagePanelController.cs` | `Dev_FloodDamagePanelController.cs` | Caller FloodDamageUIDocumentToggle.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Flood/FloodDamageUIDocumentToggle.cs` | `Dev_FloodDamageUIDocumentToggle.cs` | Shared Dev script ownership. |
| `Assets/Dev/Scripts/Flood/FloodImpactController.cs` | `Dev_FloodImpactController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller Dev_FloodImpactValidationWindow.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Flood/FloodImpactOverlayManager.cs` | `Dev_FloodImpactOverlayManager.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller HighRiskManager.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/GameStateSummary/GameStateSummaryBuilder.cs` | `Dev_GameStateSummaryBuilder.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Controller_Scripts/InventoryToolsController.cs` | `Dev_InventoryToolsController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Controller_Scripts/PreparationCardsController.cs` | `Dev_PreparationCardsController.cs` | Shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Controller_Scripts/SimpleCameraPanZoom.cs` | `Dev_SimpleCameraPanZoom.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/GameIntroOutroSequenceController.cs` | `Dev_GameIntroOutroSequenceController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller ScenarioIntroController.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/UIToolkitFadeTransition.cs` | `Dev_UIToolkitFadeTransition.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller GameIntroOutroSequenceController.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/UITypewriterController.cs` | `Dev_UITypewriterController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller GameIntroOutroSequenceController.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/UIVisibilityGroupController.cs` | `Dev_UIVisibilityGroupController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller GameIntroOutroSequenceController.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/MainMenuController.cs` | `Dev_MainMenuController.cs` | Serialized binding in Scenes/MainMenu.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/ScenarioIntroController.cs` | `Dev_ScenarioIntroController.cs` | Shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Overlay/Dev_ResourceBarRuntime/Scripts/ResourceBarRuntimeController.cs` | `Dev_ResourceBarRuntimeController.cs` | Caller GlobalHUDController.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/CursorManager.cs` | `Dev_CursorManager.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/SharedGameButtons.uss` | `Dev_SharedGameButtons.uss` | Production path references in UI_HUD/MissionChecklistPanel.uxml, UI_Panels_Tooltips/AdvisorPanel.uxml. |
| `Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs` | `Dev_JsonMapLoader.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller FloodDamageUIDocumentToggle.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/PanelController/ActionsPanelController.cs` | `Dev_ActionsPanelController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/PanelController/AlertsController.cs` | `Dev_AlertsController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/PanelController/CollapsiblePanelController.cs` | `Dev_CollapsiblePanelController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Score/ScoringSceneController.cs` | `Dev_ScoringSceneController.cs` | Serialized binding in PrototypeScenes/Dev_Codex.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Zones/GlobalHUDController.cs` | `Dev_GlobalHUDController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller HoverTileTooltip.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Zones/HighRiskManager.cs` | `Dev_HighRiskManager.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller FloodImpactOverlayManager.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Zones/HoverTileTooltip.cs` | `Dev_HoverTileTooltip.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Scripts/Zones/MapHoverTooltipController.cs` | `Dev_MapHoverTooltipController.cs` | Shared Dev script ownership. |
| `Assets/Dev/Scripts/Zones/ZoneActionToast.cs` | `Dev_ZoneActionToast.cs` | Shared Dev script ownership. |
| `Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs` | `Dev_ZoneBaselineRiskController.cs` | Serialized binding in Scenes/PlayableTilemap.unity, caller FloodImpactController.cs, shared Dev script ownership. |
| `Assets/Dev/Scripts/Zones/ZoneInfoHoverToggle.cs` | `Dev_ZoneInfoHoverToggle.cs` | Serialized binding in Scenes/PlayableTilemap.unity, shared Dev script ownership. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/AI_blue_white_Icon.png` | `Dev_AI_blue_white_Icon.png` | Production path references in UI_Panels_Tooltips/AdvisorMain.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/Corporate.jpg` | `Dev_Corporate.jpg` | Production path references in UI_Panels_Tooltips/ScorePanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/Incorrect_Checkbox_icon.png` | `Dev_Incorrect_Checkbox_icon.png` | Production path references in UI_HUD/MissionChecklistPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/Info_icon.png` | `Dev_Info_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/Info_icon_blue.png` | `Dev_Info_icon_blue.png` | Production path references in UI_HUD/InventoryTools.uxml, UI_Panels_Tooltips/AdvisorBigPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/Plain_Checkbox_icon.png` | `Dev_Plain_Checkbox_icon.png` | Production path references in UI_HUD/MissionChecklistPanel.uxml, UI_Panels_Tooltips/CommunicationPanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/Political.jpg` | `Dev_Political.jpg` | Production path references in UI_Panels_Tooltips/ScorePanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/Shield_icon.png` | `Dev_Shield_icon.png` | Production path references in PreparationCards/Preparation_Cards.uxml, UI_Panels_Tooltips/ScorePanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/axe_icon.png` | `Dev_axe_icon.png` | Production path references in UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/axe_icon_2.png` | `Dev_axe_icon_2.png` | Production path references in UI_HUD/InventoryTools.uxml, UI_Panels_Tooltips/AdvisorMain.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/block_icon.png` | `Dev_block_icon.png` | Production path references in UI_HUD/ActionsPanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/check_box_tick_icon.png` | `Dev_check_box_tick_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_Panels_Tooltips/CommunicationPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/check_box_wrong_icon.png` | `Dev_check_box_wrong_icon.png` | Production path references in UI_Panels_Tooltips/CommunicationPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/checkbox_tick_icon.png` | `Dev_checkbox_tick_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_HUD/MissionChecklistPanel.uxml, UI_Panels_Tooltips/CommunicationPanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/circle_icon.png` | `Dev_circle_icon.png` | Production path references in UI_Panels_Tooltips/AdvisorBigPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/coin_icon.png` | `Dev_coin_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/communicate_icon.png` | `Dev_communicate_icon.png` | Production path references in UI_HUD/ActionsPanel.uxml, UI_HUD/InventoryTools.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/evac_icon 1.png` | `Dev_evac_icon 1.png` | Production path references in UI_HUD/ActionsPanel.uxml, UI_HUD/InventoryTools.uxml, UI_Panels_Tooltips/ScorePanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/graph_icon.png` | `Dev_graph_icon.png` | Production path references in UI_HUD/ActionsPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/grid_white_icon.png` | `Dev_grid_white_icon.png` | Production path references in UI_Panels_Tooltips/CommunicationPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/grill_icon.png` | `Dev_grill_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/home_white_icon.png` | `Dev_home_white_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml, UI_Panels_Tooltips/CommunicationPanel.uxml, UI_Panels_Tooltips/ScorePanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/idea_lightbulb_icon.png` | `Dev_idea_lightbulb_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/maintenance_icon.png` | `Dev_maintenance_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/next_icon.png` | `Dev_next_icon.png` | Production path references in UI_HUD/AlertsPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/npc_portrait.png` | `Dev_npc_portrait.png` | Production path references in UI_Panels_Tooltips/AdvisorBigPanel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml, UI_Panels_Tooltips/AdvisorPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/pending_time_icon.png` | `Dev_pending_time_icon.png` | Production path references in UI_Panels_Tooltips/CommunicationPanel.uxml, UI_Panels_Tooltips/ScorePanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/population_icon.png` | `Dev_population_icon.png` | Production path references in UI_HUD/ResourceBar.uxml, UI_Panels_Tooltips/CommunicationPanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/pre_crisis_icon.png` | `Dev_pre_crisis_icon.png` | Production path references in UI_HUD/ResourceBar.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/public_icon.png` | `Dev_public_icon.png` | Production path references in PreparationCards/Preparation_Cards.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/rain_cloud_icon.png` | `Dev_rain_cloud_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/red_caution_icon.png` | `Dev_red_caution_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_HUD/AlertsPanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/residents.jpg` | `Dev_residents.jpg` | Production path references in UI_Panels_Tooltips/ScorePanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/shelter_icon.png` | `Dev_shelter_icon.png` | Production path references in UI_HUD/ActionsPanel.uxml, UI_HUD/InventoryTools.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/storm_icon.png` | `Dev_storm_icon.png` | Production path references in UI_HUD/ResourceBar.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/tradef_icon.png` | `Dev_tradef_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/turn_icon.png` | `Dev_turn_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_HUD/ResourceBar.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/tutorial_icon.png` | `Dev_tutorial_icon.png` | Production path references in UI_HUD/ActionsPanel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/warning_icon.png` | `Dev_warning_icon.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_HUD/AlertsPanel.uxml, UI_Panels_Tooltips/ScorePanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/warning_icon_green.png` | `Dev_warning_icon_green.png` | Production path references in UI_Panels_Tooltips/CommunicationPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/warning_icon_red.png` | `Dev_warning_icon_red.png` | Production path references in UI_Panels_Tooltips/CommunicationPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/warning_icon_yellow.png` | `Dev_warning_icon_yellow.png` | Production path references in UI_Panels_Tooltips/CommunicationPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/white_building_icon.png` | `Dev_white_building_icon.png` | Production path references in PreparationCards/Preparation_Cards.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/white_focus_icon.png` | `Dev_white_focus_icon.png` | Production path references in UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/zone_icon.png` | `Dev_zone_icon.png` | Production path references in UI_HUD/ResourceBar.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/zoom_icon.png` | `Dev_zoom_icon.png` | Production path references in UI_HUD/ActionsPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_Icons/zoom_in_icon.png` | `Dev_zoom_in_icon.png` | Production path references in UI_Panels_Tooltips/AdvisorMain.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/allbackgroundstars.png` | `Dev_allbackgroundstars.png` | Production path references in UI_Scenes/MainMenu.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/clogged_drain.png` | `Dev_clogged_drain.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/tilemap_bg_img.png` | `Dev_tilemap_bg_img.png` | Production path references in UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_background_imgs/unclogged.png` | `Dev_unclogged.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/01_WhiteBorder..png` | `Dev_01_WhiteBorder..png` | Production path references in PreparationCards/Preparation_Cards.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/03_DarkBlueFrame.png` | `Dev_03_DarkBlueFrame.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml, UI_HUD/ActionsPanel.uxml, UI_HUD/InventoryTools.uxml, UI_HUD/MissionChecklistPanel.uxml, UI_HUD/ResourceBar.uxml, UI_Panels_Tooltips/AdvisorBigPanel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml, UI_Panels_Tooltips/AdvisorPanel.uxml, UI_Panels_Tooltips/CommunicationPanel.uxml, UI_Panels_Tooltips/CommunicationTowerTooltip.uxml, UI_Panels_Tooltips/IntroVideo.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/03_VioletFrame-export-export.png` | `Dev_03_VioletFrame-export-export.png` | Production path references in UI_Panels_Tooltips/ScorePanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/03_darkgreen_frame-export.png` | `Dev_03_darkgreen_frame-export.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/03_darkred_frame-export.png` | `Dev_03_darkred_frame-export.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, UI_Panels_Tooltips/AdvisorMain.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/05_RedFrame.png` | `Dev_05_RedFrame.png` | Production path references in UI_HUD/AlertsPanel.uxml, UI_Panels_Tooltips/EvacRouteTooltip.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/LightBlueFrame.png` | `Dev_LightBlueFrame.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml, UI_HUD/ActionsPanel.uxml, UI_HUD/AlertsPanel.uxml, UI_HUD/InventoryTools.uxml, UI_Panels_Tooltips/AdvisorMain.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/UI_Flat_Frame01a.png` | `Dev_UI_Flat_Frame01a.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml, UI_HUD/ActionsPanel.uxml, UI_HUD/AlertsPanel.uxml, UI_HUD/InventoryTools.uxml, UI_HUD/MissionChecklistPanel.uxml, UI_Panels_Tooltips/AdvisorBigPanel.uss, UI_Panels_Tooltips/AdvisorMain.uxml, UI_Panels_Tooltips/AdvisorPanel.uxml, UI_Panels_Tooltips/CommunicationPanel.uxml, UI_Panels_Tooltips/ScorePanel.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/UI_Flat_Frame02a.png` | `Dev_UI_Flat_Frame02a.png` | Production path references in UI_Panels_Tooltips/ZoneInfo.uxml, UI_Scenes/MainMenu.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/UI_Flat_Frame_DarkGrey.png` | `Dev_UI_Flat_Frame_DarkGrey.png` | Production path references in UI_Panels_Tooltips/AdvisorBigPanel.uss, UI_Panels_Tooltips/AdvisorBigPanel.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/UI_Flat_Frame_DarkPurple-export.png` | `Dev_UI_Flat_Frame_DarkPurple-export.png` | Production path references in PreparationCards/Extra_Info_Panel.uxml, PreparationCards/Preparation_Cards.uxml, UI_Scenes/PhaseSelection.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/UI_Flat_Frame_Green.png` | `Dev_UI_Flat_Frame_Green.png` | Production path references in UI_Panels_Tooltips/AdvisorPanel.uxml, UI_Scenes/MainMenu.uxml. |
| `Assets/Dev/Sprites/UI_Sprites/UI_panels/UI_Flat_Frame_Red.png` | `Dev_UI_Flat_Frame_Red.png` | Production path references in UI_Scenes/MainMenu.uxml. |
