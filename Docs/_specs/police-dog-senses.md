# Spec: Chó nghiệp vụ – tầm nhìn, đuổi và cắn giữ chân (`police-dog-senses`)

> Trạng thái: **Draft – chờ review**. Viết dựa trên `Runtime/Gameplay/PoliceDogBrain.cs`, `GuardBrain.cs`,
> `ScentTrailSystem.cs`, `PlayerMovementModifiers.cs`, `GuardVisionIndicator.cs` và `Docs/Map3Walkthrough.md`.
> Phương án đã chọn: **C2 – chó cắn giữ chân, guard tới bắt** (không bắt thẳng).

## Giả định

1. Chó chỉ có ở Màn 5 (Swamp, 2 con), Màn 6 (Ranger Station, 1 con), Màn 9 (Night Market, 1 con). Spec đổi hành vi
   chung trong `PoliceDogBrain`, áp cho mọi con, không sửa scene builder trừ khi cần gán field mới.
2. Chó **không bao giờ tự bắt** Rook (`PlayerStealthState.Capture()` vẫn chỉ do guard gọi).
3. Thịt vẫn ưu tiên cao nhất: đang đi ăn hoặc đang ăn thì chó bỏ qua cả mắt lẫn mũi (giữ luật "ném thịt dụ chó 8 s").
4. Cheat `GuardBrain.SensesDisabled` cũng tắt mắt của chó (giống guard).
5. Không thêm animation mới: đuổi dùng `DogMode` 2 (run), cắn dùng 4 (bark).

→ Sai giả định nào thì sửa trước khi code.

## Objective

Hiện chó chỉ có **mũi**: lần theo dấu mùi, dừng đánh hơi 0.7 s ở mỗi dấu, sủa thì gọi guard tới **vị trí con chó**. Chó
không nhìn thấy Rook, không đuổi, chạm vào Rook cũng không có gì xảy ra. Người chơi chỉ coi chó là chuông báo động
chạy chậm.

Mục tiêu: chó thành mối đe doạ thật nhưng vẫn thoát được.

- **Nhìn**: chó có hình nón nhìn; Rook lọt vào (không trốn) là bị phát hiện ngay.
- **Đuổi**: bị phát hiện thì chó chạy thẳng theo Rook, không dừng đánh hơi.
- **Cắn (C2)**: chó chạm Rook thì giữ chân Rook một lúc và gọi guard xung quanh vào **đuổi ngay**. Sau khi cắn chó nhả
  ra, đứng sủa một quãng nên Rook có cơ hội chạy hoặc trốn.
- **Báo đúng chỗ**: mọi lần chó báo guard đều chỉ **vị trí Rook** (hoặc dấu mùi mới nhất), không phải vị trí chó.

Người dùng spec: người sửa `PoliceDogBrain` và người playtest Màn 5, 6, 9.

## Hành vi

### Trạng thái của chó

```
                 ┌──────────── có thịt (ưu tiên cao nhất, như hiện tại) ───────────┐
                 ▼                                                                  │
Patrol ──ngửi được dấu──▶ Track (lần theo mùi, như hiện tại) ──────────────────────┤
   ▲  ▲                        │ thấy Rook                                          │
   │  │                        ▼                                                    │
   │  └──mất dấu 3 s──── Chase (chạy thẳng theo Rook) ──chạm Rook──▶ Bite ──────────┘
   │                           ▲                                      │ hết hồi chiêu
   └──────── không mùi, không thấy ───────────────────────────────────┘ (về Track/Chase)
```

| Trạng thái | Di chuyển | `DogMode` | Ghi chú |
|---|---|---|---|
| Patrol | `patrolSpeed` theo `patrolPoints` | 1 | như hiện tại |
| Track | `moveSpeed` theo dấu mùi, dừng đánh hơi 0.7 s mỗi dấu | 2 / 3 | như hiện tại |
| **Chase** (mới) | `moveSpeed` (7) thẳng tới vị trí Rook đang thấy, hoặc vị trí cuối cùng thấy | 2 | không dừng đánh hơi |
| **Bite** (mới) | đứng yên | 4 | kéo dài `biteRecoverSeconds` |
| Eat | đứng yên | 5 | như hiện tại |

Thứ tự ưu tiên mỗi frame: **Eat / đi tới thịt → Bite → Chase → Track → Patrol**.

### 1. Tầm nhìn

Chó thấy Rook khi **đủ hết**:

- Rook không trốn (`!IsHidden`), chưa bị bắt (`!IsCaptured`), `GuardBrain.SensesDisabled == false`.
- Khoảng cách ≤ `visionRange` (mặc định **4 m**).
- Góc giữa hướng chó (`Facing`) và hướng tới Rook ≤ `visionAngle / 2` (mặc định **100°**).
- Raycast từ chó tới Rook không trúng `sightObstacles` (tường). **Nước không chặn tầm nhìn**: tách field mới
  `sightObstacles` khỏi `obstacleMask` (hiện là tường + nước, dùng cho tìm đường).
- **Vùng tối**: giống guard, trong vùng tối chó chỉ thấy Rook ở gần ≤ `GuardDetectionMath.DarkZoneSightRange` (1.5 m).
  Mũi vẫn ngửi được như cũ.

Thấy là phát hiện **ngay**, không có thanh tích luỹ như guard (chó phản xạ nhanh hơn người, còn bị giới hạn bởi tầm
ngắn 4 m).

### 2. Đuổi (Chase)

- Vào Chase khi thấy Rook. Lúc vào Chase chó **sủa** (vẫn hồi chiêu 3 s) và gọi
  `GuardBrain.TriggerAlarm(vị trí Rook, guardAlertRadius)`: guard gần đó chuyển Suspicious và đi tới chỗ Rook.
- Khi đang thấy Rook: đích chạy = vị trí Rook, cập nhật mỗi frame (`MoveToward` đã tự giới hạn tần suất tìm đường).
- Mất tầm nhìn: chạy tới vị trí cuối cùng thấy. Mất tầm nhìn quá `loseSightSeconds` (**3 s**) thì về Track. Track nối
  lại từ dấu mùi **mới nhất** trong `smellRadius` (bỏ các dấu cũ hơn), để chó không quay lại lần từ đầu đường.
- Rook trốn vào `HidingSpot` khi chó đang thấy: chó chạy tới nơi trốn, đứng sủa và gọi
  `TriggerAlarm(vị trí nơi trốn, ...)`, rồi về Track. Chó **không** lôi Rook ra.
- Thịt rơi trong `smellRadius` khi đang Chase: chó bỏ đuổi, đi ăn (giữ luật hiện tại).

### 3. Cắn giữ chân (Bite – C2)

Khi đang Chase và khoảng cách tới Rook ≤ `biteRange` (**0.6 m**), Rook không trốn, không bị bắt, và hết hồi chiêu cắn:

1. `PlayerMovementModifiers.ApplyRoot(biteRootSeconds)` – giữ chân Rook **1.5 s** (cùng cơ chế với hàng rào điện).
2. `GuardBrain.ChaseFrom(vị trí Rook, guardAlertRadius)` – guard trong **15 m** chuyển **Chase ngay**.
3. Phát âm thanh `animal.dog.bark` tại vị trí Rook, `DogMode` = 4.
4. Chó vào Bite: đứng yên `biteRecoverSeconds` (**3 s**). Hết thời gian thì: còn thấy Rook → Chase, không thì → Track.
5. Hồi chiêu cắn `biteCooldownSeconds` (**5 s**, tính từ lúc cắn) để không cắn liên tục khoá chân Rook mãi.

Thời gian: Rook bị giữ 1.5 s, chó đứng 3 s ⇒ Rook có ~1.5 s chạy trước. Rook chạy nhanh (6 m/s) chậm hơn chó (7 m/s)
nên lần sau chó vẫn đuổi kịp nếu không cắt được tầm nhìn; cách thoát là trốn, lội nước xoá mùi, ném thịt, hoặc vòng
qua tường.

### 4. Báo động đúng chỗ (sửa lỗi hiện có)

`BarkAndAlertGuards()` đổi tham số vị trí:

| Lúc sủa | Hiện tại | Sau khi sửa |
|---|---|---|
| Track bắt được dấu mới | vị trí chó | vị trí **dấu mùi mới nhất** trong `smellRadius` |
| Vào Chase | – | vị trí **Rook** |
| Cắn | – | vị trí **Rook** (và `ChaseFrom` thay vì `TriggerAlarm`) |

`NoiseSystem.Emit` của tiếng sủa vẫn phát từ **vị trí chó** (tiếng sủa đi ra từ con chó); chỉ `TriggerAlarm` /
`ChaseFrom` dùng vị trí trên.

### 5. Hiển thị

Gắn `GuardVisionIndicator` lên chó để người chơi thấy hình nón nhìn. Indicator đang nhận `GuardState`, nên chó ánh xạ:
Patrol/Track → `Patrol`, Chase → `Chase`, Bite → `Alert`, Eat → `Patrol`. Detection truyền 0 (chó không có thanh tích
luỹ) trừ Chase/Bite truyền 1.

### 6. Reset

`ResetTransientState()` (gọi khi retry checkpoint) đưa thêm về mặc định: trạng thái = Patrol, vị trí thấy cuối, đồng hồ
mất dấu, đồng hồ Bite, hồi chiêu cắn.

## Field mới trên `PoliceDogBrain`

| Field | Mặc định | Ý nghĩa |
|---|---|---|
| `player` (`PlayerStealthState`) | tự tìm trong `Awake` | ai bị nhìn / cắn |
| `sightObstacles` (`LayerMask`) | LevelKit gán `VisionMask` | chặn tầm nhìn (không gồm nước) |
| `visionRange` | 4 | m |
| `visionAngle` | 100 | độ |
| `loseSightSeconds` | 3 | s |
| `biteRange` | 0.6 | m |
| `biteRootSeconds` | 1.5 | s |
| `biteRecoverSeconds` | 3 | s |
| `biteCooldownSeconds` | 5 | s |
| `visionIndicator` (`GuardVisionIndicator`) | tự lấy nếu có | hiển thị hình nón |

## Tech Stack

Unity 6000.6.6f1, C# runtime `BreakoutIsle.Gameplay`, NUnit qua Unity Test Framework (EditMode + PlayMode). Không thêm
thư viện.

## Commands

Chạy khi Unity Editor đã đóng (`$U` = `/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity`):

```
EditMode: $U -batchmode -projectPath . -runTests -testPlatform EditMode -testResults <out>.xml -logFile <out>.log
PlayMode: $U -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter "LevelAcceptanceTests|CampaignContinuityTests" -testResults <out>.xml -logFile <out>.log
Rebuild Màn 5/6/9: $U -batchmode -quit -projectPath . -executeMethod BreakoutIsle.Editor.BatchCommands.BuildLevel05 -logFile <out>.log
                   (tương tự BuildLevel06, BuildLevel09)
```

## Project Structure

| File | Thay đổi |
|---|---|
| `Runtime/Gameplay/PoliceDogBrain.cs` | trạng thái Chase/Bite, tầm nhìn, cắn, báo đúng chỗ, reset, field mới |
| `Runtime/Gameplay/PoliceDogSenses.cs` (mới) | logic thuần, không phụ thuộc scene: `CanSee(...)`, `ShouldBite(...)`, `NextState(...)` – để unit test, cùng kiểu `GuardDetectionMath` |
| `Runtime/Gameplay/ScentTrailSystem.cs` | thêm `TryGetNewest(position, radius, now, out breadcrumb)` |
| `Editor/LevelKit.cs` (`Dog(...)`) | gán `sightObstacles = VisionMask`, thêm `GuardVisionIndicator` |
| `Scenes/Level05_Swamp.unity`, `Level06_RangerStation.unity`, `Level09_NightMarket.unity` | build lại bằng builder để nhận field mới |
| `Tests/EditMode/PoliceDogSensesTests.cs` (mới) | test logic thuần |
| `Tests/EditMode/ForestGameplayTests.cs` | thêm test reset trạng thái mới nếu cần |

## Code Style

Theo code hiện có: `sealed class`, `[SerializeField] private` + `Min(...)`, comment `/// <summary>` tiếng Anh, chuỗi
hiển thị tiếng Việt, logic thuần tách thành `static class` như `GuardDetectionMath`.

```csharp
public static class PoliceDogSenses
{
    public static bool CanSee(Vector2 dog, Vector2 facing, Vector2 rook, float range, float angle,
        bool rookHidden, bool rookInDark, bool lineBlocked)
    {
        if (rookHidden || lineBlocked) return false;
        var offset = rook - dog;
        var distance = offset.magnitude;
        var reach = rookInDark ? Mathf.Min(range, GuardDetectionMath.DarkZoneSightRange) : range;
        return distance > 0.001f && distance <= reach && Vector2.Angle(facing, offset) <= angle * 0.5f;
    }
}
```

## Testing Strategy

- **EditMode, `PoliceDogSensesTests`:**
  - `CanSee`: trong tầm + trong góc → true; ngoài tầm, ngoài góc, bị chặn, đang trốn → false; vùng tối chỉ thấy ≤ 1.5 m.
  - `ShouldBite`: đủ gần + hết hồi chiêu → true; đang trốn, đã bị bắt, còn hồi chiêu, quá xa → false.
  - Chuyển trạng thái: Track + thấy → Chase; Chase + mất dấu 3 s → Track; Chase + chạm → Bite; Bite hết 3 s → Chase
    (còn thấy) / Track; có thịt → Eat từ mọi trạng thái.
  - `ScentTrailSystem.TryGetNewest` trả dấu mới nhất trong bán kính, bỏ dấu hết hạn.
- **PlayMode (test mới trong `Tests/PlayMode`):** dựng cảnh nhỏ 1 chó + 1 guard + Rook:
  - Rook đứng trong nón nhìn → chó vào Chase trong 1 frame, guard nhận `TriggerAlarm` tại vị trí Rook.
  - Chó chạm Rook → Rook bị root 1.5 s, guard vào Chase, `IsCaptured` vẫn false.
  - Rook trốn → chó không cắn, guard được gọi tới nơi trốn.
- **Hồi quy:** `LevelAcceptanceTests` (bot chơi 11 màn, có Màn 5/6/9) và `CampaignContinuityTests` phải pass. Test
  thịt dụ chó trong `ForestGameplayTests` giữ nguyên.
- **Kiểm tra tay:** chơi Màn 5 và Màn 9, xác nhận thoát được chó bằng trốn, lội nước, ném thịt.

## Boundaries

- **Always:** giữ nguyên luật thịt và luật xoá mùi khi lội nước. Chạy EditMode + PlayMode trước khi báo xong. Mọi số
  mới là `[SerializeField]` để chỉnh trong Inspector.
- **Ask first:** sửa route bot trong `Runtime/QA/QaRoutes.cs` nếu bot Màn 5/6/9 bị chó cắn làm hỏng; đổi số mặc định
  khác bảng; thêm animation/âm thanh mới; cho chó bắt thẳng (C1).
- **Never:** gọi `PlayerStealthState.Capture()` từ chó; xoá hoặc nới lỏng test đang có để cho pass; đổi hành vi guard
  ngoài việc nhận vị trí báo động mới.

## Success Criteria

1. Rook đứng lộ trong nón nhìn của chó (≤ 4 m, ≤ 50° mỗi bên, không bị tường chặn) → chó vào Chase ngay frame đó.
2. Rook trốn, đứng sau tường, ngoài góc, hoặc trong vùng tối cách > 1.5 m → chó không thấy (chỉ còn mũi như cũ).
3. Khi Chase chó không dừng đánh hơi; mất tầm nhìn 3 s thì quay về lần mùi từ dấu mới nhất.
4. Chó chạm Rook → Rook bị giữ chân 1.5 s, guard trong 15 m vào Chase, Rook **không** bị bắt bởi chó; chó đứng 3 s
   rồi mới đuổi tiếp; không cắn lại trong 5 s.
5. Mọi `TriggerAlarm` / `ChaseFrom` do chó gọi dùng vị trí Rook hoặc dấu mùi mới nhất, không dùng vị trí chó.
6. Ném thịt vẫn kéo chó khỏi mọi trạng thái (kể cả Chase).
7. Nón nhìn của chó hiện trên màn hình, đổi màu khi Chase.
8. Retry checkpoint đưa chó về Patrol, xoá mọi đồng hồ của Chase/Bite.
9. EditMode pass hết; `LevelAcceptanceTests` và `CampaignContinuityTests` pass.

## Open Questions

1. Chó nhìn trong vùng tối: giữ giới hạn 1.5 m như guard (spec hiện tại), hay cho chó thấy xa hơn vì chó "đánh hơi
   thấy cả trong vùng tối"?
2. Lúc **thấy** Rook, chó gọi guard bằng `TriggerAlarm` (guard nghi ngờ, spec hiện tại) hay `ChaseFrom` (guard đuổi
   ngay ngay từ lúc thấy, không đợi cắn)?
3. Các con số mặc định (tầm 4 m, góc 100°, giữ chân 1.5 s, chó đứng 3 s, hồi chiêu 5 s) có ổn không?
4. Có giữ chi tiết "dừng đánh hơi 0.7 s ở **mỗi** dấu" ở trạng thái Track không, hay chỉ đánh hơi ở dấu đầu tiên?
