# Plan: Màn 9 – Chợ đêm & trung tâm

Spec: `Docs/_specs/level09-night-market.md` · Branch: `feat/create-map-3`

Đã chốt: lối ra dùng `harbor_gate` · đám đông = nhiều người dân + `DarkZone` di chuyển, che cả cảnh sát lẫn camera ·
người dân thêm làm bằng `Tools/recolor_civilians.py` · mô tả objective dịch tiếng Việt.

## Quy trình mỗi checkbox

Như `level08-sewer.md` (build bằng `BatchCommands.BuildLevel09`).

## Quyết định kiến trúc

- `Editor/Level09Layout.cs` + `Editor/Level09SceneBuilder.cs` theo khuôn Màn 7–8; map 56×40; ID `city-09-*`.
- `LevelKit.Camera(name, pos, zRotation)` gom từ `Level02SceneBuilder.CreateSecurityCamera`; cầu dao dùng
  `LevelKit.PowerSwitch(..., cameras)` có sẵn.
- `SecurityCamera.CanObserve`: thêm điều kiện bỏ qua khi người chơi `IsInDarkZone` và ở xa hơn tầm nhìn tối
  (`GuardDetectionMath.DarkZoneSightRange`), giống `GuardBrain.CanSeePlayer`.
- `Runtime/Gameplay/CrowdCluster.cs`: GameObject có trigger `DarkZone` bán kính ~2 m (không collider chặn), các người
  dân con (`CivilianWitness`) xếp quanh tâm; tuỳ chọn đi theo vòng waypoint; nghe `NoiseSystem.Emitted` từ pháo
  (bán kính 12) → dồn về điểm nổ ~8 s rồi về. Logic thuần `CrowdMath` cho EditMode test.
- Pháo phân biệt được: `SupportProjectile` gọi `NoiseSystem.Land(pos, radius)` (đã có từ Màn 7); `CrowdCluster` chỉ
  phản ứng khi radius ≥ 12 (pháo) để không bị lon/đá kéo.
- Chó R3–R4 dùng `LevelKit.Dog` sẵn có; miếng thịt `meat` đặt ở R3.

## Phase

- [ ] Phase 1: Dựng map, đồ, kẻ thù tĩnh; đi hết màn được
  - [x] Task 1.1: `Level09Layout` + `Level09LayoutTests` (9 room / 11 hành lang, không chồng lấn, chỉ vùng nối mới kề nhau, flood fill từ R0). Files: `Editor/Level09Layout.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [x] Task 1.2: Builder phần tile + map layout 9 room + `BatchCommands.BuildLevel09`/`CaptureLevel09` + `ConfigureCampaign`. Files: `Editor/Level09SceneBuilder.cs`, `Editor/BatchCommands.cs`
  - [x] Task 1.3: `LevelKit.Camera` (refactor `Level02SceneBuilder` dùng chung, Màn 2 build lại không đổi hành vi) + 5 camera nối cầu dao `market_breaker` (objective 1). Test: gạt cầu dao → cả 5 camera tắt, giữ tắt sau restore. Files: `Editor/LevelKit.cs`, `Editor/Level02SceneBuilder.cs`, `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/SecurityFeatureTests.cs`
  - [ ] Task 1.4: Nội dung room theo spec: sạp, `police_desk`, `port_pass` + checkpoint `after-pass` (R6), `harbor_gate` + `AutoAdvance` (R7), 3 `dumpster`, vùng tối, 6 support. Test hành lang trống. Files: `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [ ] Task 1.5: 6 cảnh sát + 1 chó (R3 ↔ R4) + 5 người dân đứng yên; điểm tuần tra chỉ trên ô room. Dịch mô tả `Level09_Objectives`; text kết thúc chapter cho `city-10`. Files: `Editor/Level09SceneBuilder.cs`, `Data/Level09_Objectives.asset`, `Runtime/UI/GameHudController.cs`
  - [ ] Checkpoint 1: EditMode pass; build sạch; ghost run đi hết 3 objective.

- [ ] Phase 2: Đám đông và pháo
  - [ ] Task 2.1: Thêm ≥ 2 ngoại hình người dân (`Civilian04`, `Civilian05`) bằng `recolor_civilians.py`, qua QC như Màn 7. Files: `Tools/recolor_civilians.py`, `Art/Characters/Civilian04..05/`
  - [ ] Task 2.2: `CrowdCluster` + `CrowdMath` (vùng che, đi vòng, pháo kéo về ~8 s rồi trả) + EditMode test. Files: `Runtime/Gameplay/CrowdCluster.cs`, `Tests/EditMode/CrowdClusterTests.cs`
  - [ ] Task 2.3: Camera bỏ qua người chơi trong vùng tối/đám đông (như guard) + test. Files: `Runtime/Gameplay/SecurityCamera.cs`, `Tests/EditMode/SecurityFeatureTests.cs`
  - [ ] Task 2.4: `LevelKit.Crowd(...)`; đặt cụm A (R1, đứng yên) và cụm B (R2, đi vòng). Test: không có collider chặn đường. Files: `Editor/LevelKit.cs`, `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [ ] Checkpoint 2: EditMode + PlayMode pass; PlayMode: đứng trong cụm thì cảnh sát/camera ở xa không thấy, chạy trong cụm vẫn bị hô hoán sau 2 s; pháo kéo cụm.

- [ ] Phase 3: QA route và chuyển màn
  - [ ] Task 3.1: `city-09` trong `QaRoutes`; `Ghost_Level09`, `Stealth_Level09` (cửa trước, ném pháo kéo đám đông), `Stealth_Level09_BackDoor` (cửa sau, ném thịt dụ chó). Files: `Runtime/QA/QaRoutes.cs`, `Tests/PlayMode/LevelAcceptanceTests.cs`
  - [ ] Task 3.2: Test checkpoint `after-pass` (giữ `port_pass`, camera vẫn tắt); `CampaignContinuityTests` 8 → 9 → sang 10 còn đúng `port_pass`. Files: `Tests/PlayMode/CampaignContinuityTests.cs`
  - [ ] Checkpoint 3: EditMode + PlayMode pass toàn bộ; ảnh overview Màn 9 đã duyệt.

## Rủi ro

| Rủi ro | Mức | Giảm thiểu |
|---|---|---|
| Quá nhiều kẻ thù cùng lúc → stealth route không pass | Cao | Làm cửa sau trước; bớt camera/cảnh sát nếu route kẹt (hỏi trước khi bớt) |
| Refactor camera Màn 2 làm hỏng Màn 2 | Trung bình | Build lại Màn 2 + `Stealth_Level02` pass trong Task 1.3 |
| Cụm đám đông di chuyển chồng lên người chơi/guard | Thấp | Không collider chặn; chỉ trigger |

## Verification

Mỗi checkbox: test Unity batch pass rồi mới tick. Cuối plan: 3 test acceptance Màn 9 + `after-pass` +
`CampaignContinuityTests` pass; chơi tay Màn 8 → 9 trong Editor.
