# Base: ghi chú cho Claude

Ghi chú làm việc, Claude tự đọc khi mở project. `README.md` là trang hiển thị trên GitHub, giữ nguyên: ghi chú viết vào
file này.

## Project này là gì

Khung (template) để dựng game mobile mới, không phải một game. Unity 6000.3.14f1, URP, màn dọc 1080x1920, Input System
mới, DOTween Pro, Odin, Addressables, TextMesh Pro.

- `Assets/00_Game`: phần lõi dùng chung, mọi game đều có. Thứ thêm vào đây phải dùng được cho mọi game.
- `Assets/01_<TenGame>`: code và asset riêng của game, namespace `<TenGame>`. Base không có thư mục này.

Game làm từ Base nằm cùng thư mục cha: `Rotate-Rings`, `Packing-Loop`, `Sort-Streak-Color-Puzzle` (Rope Sort). Khi cần
mẫu tính năng, xem `Rotate-Rings` trước; riêng thứ tự gọi code thì theo Rope Sort (xem "Thứ tự gọi code").

Hướng hiện tại là gameplay. Shop, IAP, gói quà, NoAds, Lobby và Avatar đã bị xoá có chủ đích, Heart và Reward được giữ:
đừng đề xuất thêm tính năng liveops/meta.

## Bắt đầu game mới: làm theo thứ tự

1. Hỏi gộp một lần những gì chưa được cho biết: tên game, cách chơi (kèm game tham khảo nếu có), khi nào thắng/thua, 2D hay
   3D, đường dẫn art, level JSON hay asset, có booster không.
2. Dựng khung theo mục "Dựng game mới từ Base".
3. Làm phần chơi cho một level, dùng hình tạm nếu thiếu art. Dừng lại để chủ project chơi thử và góp ý.
4. Ổn rồi mới ghép thắng/thua, thêm level, art, âm thanh, và đổi các màn hình còn lại.

## Nguồn art

Art do chủ project cung cấp, ở mọi game và kể cả asset tách từ bản build game cũ, là của chủ project. Đã xác nhận nhiều
lần: cứ dùng, KHÔNG hỏi hay nhắc lại về quyền sở hữu. Mỗi game ghi đường dẫn nguồn art trong `CLAUDE.md` của nó; sprite cắt ra để ở `Assets/01_<TenGame>/Arts/`.

## Mỗi game phải có Game Config

Một chỗ để chỉnh thông số và thử nhanh game: dữ liệu ở `GameConfigSO`, cửa sổ ở `Tools/<Ten Game>/Game Config`. Trong đó có
gì là tuỳ cơ chế của từng game. Base mới có `GameConfigSO`, chưa có cửa sổ.

## Đã chốt cho template

Các game khác nhau về cơ chế, nên lõi chỉ giữ phần không phụ thuộc cơ chế.

- Booster: phần chung (số lượng, khoá/mở, popup mua) sẽ đưa vào lõi, game không dùng thì tắt. Chưa làm.
- Dữ liệu level: JSON hay asset là do chủ project chọn theo từng game. Hỏi khi bắt đầu game, đừng tự quyết.
- Chơi lại: load lại scene bằng `SceneTransitionManager.Instance.ReloadScene()`, không tự dọn level cũ trong cùng scene.
  Rope Sort làm khác vì game đơn giản, đừng lấy làm mẫu ở điểm này.
- Trừ tim khi chơi lại hoặc thua: để sau, chưa làm.

## Cách làm việc

- Trả lời bằng tiếng Việt.
- Chỉ sửa đúng phạm vi được yêu cầu. Không sửa YAML của prefab/scene: làm phần code, rồi nói ngắn gọn cần kéo thả gì
  trong Editor.
- Không tự bấm Play để test. Dừng ở mức compile sạch, không lỗi Console; chủ project tự chơi thử.
- Không thêm comment vào code.
- Đổi tên hoặc di chuyển file từ shell: đóng Unity trước, `git mv` cả file lẫn `.meta`. Mất `.meta` là mất GUID và đứt
  mọi tham chiếu.

## Luồng chạy

1. `GameManager.Bootstrap` chạy trước khi scene đầu tiên load, tự tạo prefab `Assets/00_Game/Resources/GameManager`. Vì
   vậy bấm Play ở scene nào cũng được. Đừng đặt GameManager vào scene, đừng dời nó khỏi `Resources`.
2. `GameManager.OnAwake` gọi `Init` lần lượt: SceneTransition, Audio, Toast, Heart, Reward.
3. `LoadingScene` load `GamePlayScene` qua `SceneTransitionManager`.
4. `GamePlayScene` của Base mới có Canvas, SafeArea, PopupManager và nút Setting, chưa có gameplay.

Đổi scene bằng `SceneTransitionManager.Instance.LoadScene(SceneName.X)` hoặc `ReloadScene()`. Scene cần thời gian chuẩn bị
thì gọi `HoldReveal()`, xong gọi `NotifySceneReady()` để mở màn.

## Thứ tự gọi code (bắt buộc)

Chủ project tự kiểm soát thứ tự chạy, nên KHÔNG dùng `Awake`/`Start`/`OnEnable` để setup.

- Mỗi scene có đúng một điểm vào. Scene chơi là `GamePlayController : Singleton<...>`: trong `OnAwake`, nó gọi `Init(...)`
  của từng phần, cha gọi con, theo thứ tự nhìn thấy được ngay trong code.
- Script mới có `public void Init(...)`, nhận thứ nó cần qua tham số. Cha giữ tham chiếu và gọi, không tự đi tìm.
- Đăng ký sự kiện trong `Init`, huỷ trong `OnDestroy`. `Update` không chạy khi chưa `Init`.
- Singleton trong scene dùng `InitSingleton<T>`: cha gọi `InitInstance()` rồi `Init()`.
- Popup dùng `Init`/`InitState` của `BaseBox`.
- Ngoại lệ: hiệu ứng tự chạy, không phụ thuộc script khác (`UIPressScale`, `UIWobble`, `UIRotateLoop`,
  `TMPCurvedText`...).

Mẫu đúng: `GamePlayController.cs` của Rope Sort. Rotate-Rings dùng `Awake`/`OnEnable` khắp nơi, đừng chép cách đó; code lấy
từ đó sang phải đổi về `Init`.

Trong Base còn vài chỗ chưa theo: `PopupManager`, `SettingButton`, `HeartView`, `CoinView`, `PopupTopBar`, `MoreLivesBox`,
`SafeArea`, `SplashView`. Lưu ý `PopupManager.Instance` còn null khi `GamePlayController.OnAwake` chạy nếu controller có thứ
tự chạy sớm hơn (Rope Sort đặt -100): đừng mở popup trong `Init`.

Hướng sửa dự kiến, chưa làm trong Base. Chỉ làm khi chủ project yêu cầu:

1. Thêm `GamePlayController` làm điểm vào duy nhất của `GamePlayScene`.
2. Chuyển các script ở trên sang `Init`, do cha gọi; `PopupManager` thành `InitSingleton`.
3. `LoadingController` làm điểm vào của `LoadingScene`, gọi `Init` của `SplashView`.

## Quy ước code

- Async: `Awaitable` của Unity, không dùng UniTask. Phần còn thiếu nằm trong `AwaitableEx` (`Forget`, `WaitUntil`,
  `WaitRealtimeAsync`, `ToAwaitable` cho tween). Huỷ bằng `destroyCancellationToken`.
- ScriptableObject: `<Domain>CatalogSO` (nhiều dòng, tra theo id) hoặc `<Domain>ConfigSO` (một bộ thông số). Dòng bên
  trong là `<Domain>Entry`. Tên file, class và asset giống nhau. Asset ở `Configs/<Domain>/`, chỉ thêm `Resources/` khi
  load bằng `Resources.Load`, và khi đó khai `const RESOURCE_PATH`. `menuName` là `Base/<Domain>/...`, riêng game thì dùng
  tên game.
- Module lõi: `Scripts/Core/<Domain>/`, script để gắn lên GameObject ở `Components/`, cửa sổ Odin ở `Editor/` với menu
  `Modules/<Domain>`. `DevTools` chỉ chứa công cụ chung, không chứa module.
- Chữ dùng TMP, không dùng `Text` cũ.

## Pool, sự kiện, Update (bắt buộc)

Lõi đã có sẵn pool và event bus. Dùng chúng, không viết cái mới.

**Object pool: `SimplePool2`**

- Thứ sinh ra rồi mất đi nhiều lần trong lúc chơi (đạn, quái, hiệu ứng, coin bay, chữ nổi) phải lấy từ pool, không
  `Instantiate`/`Destroy`. Thứ chỉ tạo một lần lúc dựng level hoặc mở popup thì `Instantiate` được.
- Lấy: `SimplePool2.Spawn(prefab, pos, rot)`. Trả: `SimplePool2.Despawn(obj)`. Tạo sẵn: `PoolPreLoad(prefab, số lượng, cha)`.
- Không tự `SetActive(false)` thay cho `Despawn`: object đang tắt thì `Despawn` bỏ qua, nó không về pool nữa.
- Object lấy ra còn nguyên trạng thái cũ. Gọi `Init(...)` sau mỗi lần `Spawn` để đặt lại; trước `Despawn` thì `DOKill` tween.
- `Spawn` không nhận cha. Với UI, gọi `SetParent(cha, false)` ngay sau khi lấy.
- Load lại scene thì object trong pool mất theo scene, nhưng danh sách pool là static nên còn. Gọi `SimplePool2.ClearPool()`
  ở dòng đầu `GamePlayController.OnAwake`.
- Hiệu ứng hạt: gắn `ParticleFx`, `Spawn` rồi gọi `PlayPooled()`, chạy xong nó tự về pool.

**Event bus: `EventDispatcher`**

- `this.RegisterListener(EventID.X, Ham)`, `this.RemoveListener(...)`, `this.PostEvent(EventID.X, data)`. Thêm sự kiện vào
  `EventID` với số ghi rõ, kèm kiểu dữ liệu gửi đi.
- Dùng khi nơi gửi không cần biết ai nghe (coin đổi, thắng level). Cha gọi con thì gọi hàm thẳng, không qua sự kiện.
- Đăng ký một lần trong `Init`, luôn huỷ trong `OnDestroy`. Không dùng lambda, vì không huỷ được.
- `EventDispatcher` nằm trong scene, load lại scene là mọi đăng ký mất. Manager sống qua scene (con của `GameManager`) được
  gửi, nhưng đừng đăng ký nghe.
- Không gửi sự kiện mỗi frame.

**Update**

- Chỉ dùng `Update` cho thứ thật sự đổi mỗi frame: input, di chuyển, vật lý. Còn lại: đổi giá trị thì dùng sự kiện, chuyển
  động thì DOTween, chờ hoặc đếm giờ thì `Awaitable`, đồng hồ đếm ngược thì `BindCooldown`.
- Nhiều object cùng loại (đạn, quái): một manager có `Update` duyệt danh sách và gọi `Tick(dt)`, không để mỗi con một `Update`.
- Trong `Update` không `GetComponent`, `Find`, `Camera.main`, LINQ, hay ghép chuỗi. Lấy tham chiếu một lần ở `Init`.
- Text chỉ gán lại khi giá trị đổi.

## Làm việc thường gặp

**Thêm popup**

1. Class `XBox : BaseBox` trong `Scripts/UI/Boxes/`, để ngoài namespace: `preload` tìm class theo tên trần nên không thấy
   class có namespace. Thêm `IPopupScale` nếu muốn hiệu ứng phóng to. `Init` chạy một lần, `InitState` chạy mỗi lần mở.
2. Prefab trùng tên class, ở `Prefabs/Popups/`, gán `mainPanel`, `canvasGroup`, `closeButtons`.
3. `Tools/DevTool` > Addressable: chọn thư mục popup, Quét, rồi "Tích & Sinh Script". Địa chỉ Addressable phải trùng tên
   class.
4. `Modules/Popup Catalog`: tự thêm dòng mới; chỉnh `preload`, độ tối nền, đóng khi bấm nền. Có nút Show để thử lúc Play.
5. Mở: `PopupManager.Show<XBox>(box => box.Setup(...)).Forget()`. `cover: true` thì ẩn popup bên dưới, đóng xong nó hiện
   lại.

**Lưu dữ liệu**: thêm key vào `StringHelper`, property vào `UseProfile`. Không gọi `PlayerPrefs` trực tiếp, `GamePrefs` có
cache. Xem và xoá save ở `Modules/Save Editor`.

**Coin**: đổi `UseProfile.Coin` xong phải tự `PostEvent(EventID.CHANGE_COIN)`, nếu không thanh coin không cập nhật.

**Thêm loại thưởng**: thêm dòng ở `Modules/Reward`, Generate Keys, rồi viết cách cộng trong `RewardBindings`. `Grant` chỉ
cộng, `ShowAsync` chỉ mở popup, `ClaimAsync` làm cả hai.

**Tim**: `HeartManager.Instance.TryUseHeart()` trước khi chơi; hết tim thì mở `MoreLivesBox`. Thông số và nút thử ở
`Modules/Heart`.

**Âm thanh**: thêm ở `Modules/Audio`, Generate Keys, gọi `AudioManager.Instance.PlaySfx(AudioKeys.X)`. Nút có
`UIPressScale` đã tự kêu và rung, đừng phát thêm trong `onClick`.

**Ngôn ngữ**: chữ nằm trên Google Sheet. Sửa sheet, rồi `Modules/Localization` > "Tải sheet → JSON + Keys" (phải thoát
Play). Chữ tĩnh gắn `LocalizedTMP`, trong code dùng `LocalizationManager.Get(LocalizationKeys.X)`.

**Chữ cong**: gắn `TMPCurvedText` lên object có TMP, chỉnh `arcDegrees` (dương vồng lên, âm võng xuống). `CurvedTMP` là bản
cũ, chỉ còn `LoseBox` dùng; chữ mới dùng `TMPCurvedText`.

**Scene mới**: thêm vào Build Settings và `SceneName`. Menu `OpenScene` (Alt+1, Alt+2...) tự sinh lại.

Không sửa tay các file tự sinh: `AudioKeys`, `RewardKeys`, `LocalizationKeys`, `PathPrefabs`, `LocalizationData.json`,
`Assets/Editor/SceneSwitcherMenu_Generated.cs`. Chú thích đầu file `AudioKeys` và `RewardKeys` còn ghi `Tools/DevTool`, nay
là `Modules/...`.

## Dễ nhầm

- **Level không đổi trong Editor**: `GameConfigSO` đang bật `testing`, nên `CurrentLevel` luôn là `levelTest`. Bản build bỏ
  qua cờ này.
- **Biến static không tự reset**: Fast Play Mode đang bật (không reload domain và scene). Static mới có trạng thái thì
  reset bằng `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`, như `LocalizationManager`.
- **Nút chưa làm gì**: `WinBox.btnNext`, `LoseBox.btnTryAgain` / `btnBackToLobby`, `QuitLevelBox.btnLeave` / `btnRestart` và
  mọi nút của `CheatBox` chưa được nối trong Base, mỗi game tự nối. `EventID.LEVEL_COMPLETE` cũng chưa có nơi nào phát.

## Màn hình phải đổi cho mỗi game

Các màn hình này trong Base còn hình và chữ của game quán nước cũ. Giữ khung và logic, thay phần nhìn theo art của game.

- **Thắng** (`WinBox`, `WinCelebration`, `WinDrinkItem`): nhân vật ở `Arts/Character/Cheer` và `IdleJumpHappy`, hình ở
  `Arts/UI/Win`, kiểu hoá đơn (ngày, dòng doanh thu, con dấu), chữ "Well Served!".
- **Thua** (`LoseBox`): nhân vật khóc ở `Arts/Character/Cry`, mây mưa ở `Arts/UI/Lose`, chữ "Level Failed".
- **Cài đặt** (`SettingGameBox`): nền, nút, icon ở `Arts/UI/Common` và `Arts/UI/Setting`. Nút Home chỉ cần khi game có màn
  hình chính. Ẩn `btnCheat` ở bản phát hành.
- **Thoát level** (`QuitLevelBox`): đang ghi "QUIT AND LOSE 1 HEART", trong khi Base chưa trừ tim. Đổi chữ hoặc làm trừ tim.
- **Loading** (`LoadingScene`, `SplashView`): nền, logo, slogan.
- **Chữ dùng chung**: `UI.Level` đang là "Day {0}" / "Ngày {0}", đổi trên Google Sheet nếu game gọi là Level. Mỗi game nên
  có sheet riêng, vì sửa sheet chung là ảnh hưởng game khác.

## Dựng game mới từ Base

1. Base là template trên GitHub: tạo repo mới từ template rồi clone về. Nếu clone thẳng Base thì đổi `origin` sang repo của
   game trước khi push, kẻo đẩy nhầm code game vào Base.
2. Project Settings > Player: đổi cả `companyName` (đang là `DefaultCompany`) và `productName` (đang là `PixelFlow`) thành
   tên project, và đổi package name (đang là package mẫu của Unity). Trong Editor, save lưu theo cặp company/product: các
   project trùng tên sẽ dùng chung một save. Đổi tên xong thì save cũ trong Editor không còn được đọc.
3. Tạo `Assets/01_<TenGame>` gồm `Arts`, `Audio`, `Levels`, `Prefabs`, `Scripts`. Viết `GamePlayController`, gắn vào
   `GamePlayScene`. Làm cửa sổ Game Config.
4. Thay các màn hình ở mục "Màn hình phải đổi cho mỗi game", nối các nút ở mục "Dễ nhầm", đặt lại `GameConfigSO`.
5. Viết lại `CLAUDE.md` cho game: tên game, nguồn art, cách làm level. Giữ các mục về lõi.

## Đồng bộ giữa Base và game

So sánh `00_Game` bằng `diff -rq --strip-trailing-cr --exclude='*.meta'`, vì khác kiểu xuống dòng làm file nào cũng báo
khác. Khi copy script, copy cả `.meta`.

Tính tới 2026-12-24, game đã có mà Base chưa có:

- Cả Rotate-Rings và Rope Sort: `ScreenArea` (kèm `ScreenAreaEditor`), `AudioManager.Sfx` / `SfxSource` /
  `SfxStep` / `StopMusic`, `BaseBox.ShowsTopBar`, `GameConfigSO.SetLevelTest`.
- Chỉ Rope Sort: `PopupManager.CloseAll`, `UIFlipbook`.
