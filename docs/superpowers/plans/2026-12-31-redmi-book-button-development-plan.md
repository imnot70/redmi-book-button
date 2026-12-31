# Redmi Book Button ModeProfile 键位映射实现计划

> **For agentic workers:** 按任务逐项实施前，使用 `subagent-driven-development`（推荐）或 `executing-plans` 子技能。任务使用 checkbox 跟踪。

**Goal:** 实现一个 Windows 托盘程序，长按 Redmi 专用键打开设置，短按循环切换 `ModeProfile`，并按活动模式全局重映射键位。

**Architecture:** 核心模式模型、映射算法、设置存储和按键状态机放入无 UI 依赖的 Core 项目。Windows App 项目通过 Raw Input 监听专用键，通过按需启用的低级键盘钩子与 `SendInput` 实现普通键映射；第一版只注册 `KeyboardMappingFeature`，但模式协调和 OSD 不绑定单一功能。

**Tech Stack:** C#、当前受支持的 .NET LTS（实施时目标为 .NET 10）、WinForms、Win32 Raw Input / `WH_KEYBOARD_LL` / `SendInput`、`System.Text.Json`、xUnit（仅测试项目）。

**Spec:** `docs/superpowers/specs/2026-12-31-redmi-book-button-design.md`

## Global Constraints

- 目标为 Windows 用户交互会话；程序以托盘应用运行，不实现 Windows Service。
- 当前专用键已验证为 `VK 0xFF`、扫描码 `0x72`；按键匹配必须严格限定到该特征。
- `ModeProfile` 的默认模式必须包含在循环中且不可删除；第一版只实现键位映射功能模块。
- 专用键优先由 Raw Input 监听；普通键重映射钩子仅在活动模式包含映射或仍有待配对来源 key-up 时启用。无映射模式下如有待释放键，钩子只处理旧 key-up、新按键直通，清空后卸载。
- 未映射键必须传给后续钩子；程序自己的 `SendInput` 事件必须被识别并跳过。
- 映射必须按物理来源键进行按下/松开配对；模式切换不能提前释放按住的目标键，须待该来源物理松开。退出、挂起/设备移除恢复和托盘“释放卡键”必须执行 `ReleaseAll`。
- 不记录或上传普通键盘输入、文本内容或按键历史；默认不要求管理员权限，不安装键盘驱动。
- 本工具和 PowerToys Keyboard Manager 等全局重映射器同时启用时不保证结果；自定义映射模式需显示冲突提示。
- 本机当前没有 .NET SDK，仅有 .NET Desktop Runtime 8.0.7 与 .NET Framework C# 编译器。目标 .NET 10 的 SDK/桌面运行时须经用户同意后从官方渠道安装；安装前不启动代码构建。
- 不创建 Git 提交，除非用户另行明确要求。

## 文件结构

- `RedmiBookButton.sln`：解决方案。
- `src/RedmiBookButton.Core/RedmiBookButton.Core.csproj`：平台无关的模式、配置、按键映射和短长按状态机。
- `src/RedmiBookButton.Core/Modes/ModeProfile.cs`：模式和功能设置数据模型。
- `src/RedmiBookButton.Core/Modes/IModeFeatureHandler.cs`：内建模式功能处理器接口及应用结果。
- `src/RedmiBookButton.Core/Modes/ModeManager.cs`：模式选择、循环和应用失败处理。
- `src/RedmiBookButton.Core/Input/KeyStroke.cs`：虚拟键码、扫描码与扩展标记。
- `src/RedmiBookButton.Core/Input/KeyboardMappingEngine.cs`：纯键位映射状态机。
- `src/RedmiBookButton.Core/Input/ShortcutPressStateMachine.cs`：专用键短按/长按状态机。
- `src/RedmiBookButton.Core/Configuration/AppSettings.cs`：版本化应用设置和默认配置。
- `src/RedmiBookButton.Core/Configuration/SettingsValidator.cs`：模式和键位配置校验。
- `src/RedmiBookButton.Core/Configuration/SettingsStore.cs`：JSON 加载、版本检查和原子保存。
- `src/RedmiBookButton.App/RedmiBookButton.App.csproj`：WinForms 托盘应用，目标 `net10.0-windows`。
- `src/RedmiBookButton.App/Program.cs`：WinForms 应用入口。
- `src/RedmiBookButton.Core/Modes/ModeCoordinator.cs`：协调模式应用结果、活动模式持久化和保存失败状态；可独立测试。
- `src/RedmiBookButton.App/Tray/TrayApplicationContext.cs`：托盘生命周期、菜单和退出清理。
- `src/RedmiBookButton.App/Input/RawInputHost.cs`：隐藏窗口、Raw Input 注册和专用键过滤。
- `src/RedmiBookButton.App/Input/LowLevelKeyboardHook.cs`：低级钩子生命周期和 Win32 事件翻译。
- `src/RedmiBookButton.App/Input/SendInputKeyboardSink.cs`：合成键盘事件及本程序注入标记。
- `src/RedmiBookButton.Core/Input/IKeyboardRemappingController.cs`：Core 与 Windows 键盘运行时之间的边界。
- `src/RedmiBookButton.Core/Modes/KeyboardMappingFeatureHandler.cs`：第一版键位映射模式处理器。
- `src/RedmiBookButton.App/Input/KeyboardRemappingController.cs`：组合映射引擎、低级钩子和 SendInput。
- `src/RedmiBookButton.App/UI/SettingsForm.cs`：短按设置、模式列表和阈值配置。
- `src/RedmiBookButton.App/UI/KeyMappingEditorControl.cs`：单键来源/目标映射编辑。
- `src/RedmiBookButton.App/UI/ModeToastForm.cs`：不抢焦点的半透明模式提示。
- `src/RedmiBookButton.App/Startup/StartupRegistrationService.cs`：可选的当前用户登录启动。
- `tests/RedmiBookButton.Core.Tests/RedmiBookButton.Core.Tests.csproj`：平台无关的 Core 单元测试。
- `tests/RedmiBookButton.Core.Tests/`：配置、模式、状态机和映射行为测试。
- `tests/RedmiBookButton.App.Tests/RedmiBookButton.App.Tests.csproj`：Windows App 控制器单元测试，使用 fake hook/input sink，不安装真实钩子。
- `tests/RedmiBookButton.App.Tests/Input/KeyboardRemappingControllerTests.cs`：模式切换 drain 与 `SendInput` 故障策略测试。
- `.gitignore`：忽略 .NET 构建输出和本机 IDE 文件。

## Review Focus

1. 专用键重复按下、重复抬起或按下/抬起事件不完整时，不得重复切换模式或误触发长按；由 Task 4 的 `ShortcutPressStateMachine` 测试覆盖。
2. 左右 Ctrl/Alt/Shift 和 Caps Lock 映射不得混淆，Caps Lock 映射为修饰键时不得意外切换锁定状态；由 Task 5 的映射引擎测试与 Task 6 的手工验证覆盖。
3. 按住来源键时切换模式或多个来源映射到同一目标键，不得提前释放或遗留目标键；由 Task 5 的按键状态测试覆盖。
4. 本程序注入的事件不得再次被本程序重映射，未映射的键必须继续传给 PowerToys 等后续钩子；由 Task 6 的隔离硬件验证和手工检查覆盖。
5. 设置损坏/不支持的 schema、保存失败、钩子注册失败或 `SendInput` 失败时必须报告真实状态、避免自动覆盖配置并尽力释放目标键；由 Task 3 的存储/协调测试、Task 6 的 fake-sink 故障测试和 Task 8 的手工检查覆盖。

---

### Task 1: 建立 .NET 解决方案和测试基线

**Files:**
- Create: `RedmiBookButton.sln`
- Create: `src/RedmiBookButton.Core/RedmiBookButton.Core.csproj`
- Create: `src/RedmiBookButton.App/RedmiBookButton.App.csproj`
- Create: `tests/RedmiBookButton.Core.Tests/RedmiBookButton.Core.Tests.csproj`
- Create: `tests/RedmiBookButton.App.Tests/RedmiBookButton.App.Tests.csproj`
- Create: `.gitignore`

**Interfaces:**
- `RedmiBookButton.App` references `RedmiBookButton.Core`。
- `RedmiBookButton.Core.Tests` references `RedmiBookButton.Core` only。
- `RedmiBookButton.App.Tests` targets `net10.0-windows` and references App/Core to test the injected keyboard controller without installing a real hook。
- App targets `net10.0-windows` with WinForms; Core and Core unit tests target `net10.0`。

- [ ] **Step 1: 确认开发工具链安装许可**

  本机没有 .NET SDK。先向用户确认安装当前受支持的 .NET 10 SDK 和 Windows Desktop Runtime；未获确认前不执行安装或构建命令。

- [ ] **Step 2: 创建解决方案和三个项目**

  用官方 .NET 10 SDK 建立 Core 类库、WinForms App、Core xUnit 测试项目和 Windows App xUnit 测试项目；测试包只添加到测试项目，不进入应用运行依赖。

- [ ] **Step 3: 验证空项目构建**

  Run: `dotnet restore RedmiBookButton.sln`
  Expected: 所有项目还原成功。

  Run: `dotnet build RedmiBookButton.sln -c Debug`
  Expected: Core、App 和测试项目构建成功。

  Run: `dotnet test RedmiBookButton.sln -c Debug`
  Expected: 测试项目被发现并通过（初始为 0 tests）。

---

### Task 2: 定义 ModeProfile、按键和设置模型

**Files:**
- Create: `src/RedmiBookButton.Core/Modes/ModeProfile.cs`
- Create: `src/RedmiBookButton.Core/Modes/IModeFeatureHandler.cs`
- Create: `src/RedmiBookButton.Core/Input/KeyStroke.cs`
- Create: `src/RedmiBookButton.Core/Input/IKeyboardRemappingController.cs`
- Create: `src/RedmiBookButton.Core/Configuration/AppSettings.cs`
- Create: `src/RedmiBookButton.Core/Configuration/SettingsValidator.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Modes/SettingsValidatorTests.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Configuration/AppSettingsDefaultsTests.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Input/KeyStrokeTests.cs`

**Interfaces:**

```csharp
public readonly record struct KeyStroke(ushort VirtualKey, ushort ScanCode, bool IsExtended);
public sealed record KeyMapping(KeyStroke From, KeyStroke To);
public sealed record KeyboardMappingSettings(IReadOnlyList<KeyMapping> Mappings);
public sealed record ModeFeatureSettings(KeyboardMappingSettings KeyboardMapping);
public sealed record ModeProfile(string Id, string Name, ModeFeatureSettings Features);
public sealed record ModeFeatureResult(bool Succeeded, string? Message);
public interface IModeFeatureHandler
{
    string FeatureId { get; }
    IReadOnlyList<string> Validate(ModeProfile mode);
    ModeFeatureResult Apply(ModeProfile mode);
}
public interface IKeyboardRemappingController
{
    ModeFeatureResult Enable(IReadOnlyList<KeyMapping> mappings);
    ModeFeatureResult Disable();
}
public enum ShortPressAction { None, CycleModes }
```

`KeyStroke` 在来源匹配时优先使用 `(ScanCode, IsExtended)`；扫描码为零时回退到 `VirtualKey`。目标事件在有扫描码时按扫描码注入，否则按虚拟键码注入；虚拟键码仍用于显示名称。

`AppSettings` contains `SchemaVersion`, `ActiveModeId`, `ShortPressAction`, `LongPressThresholdMs`, `OverlayDurationMs`, and ordered `Modes`。`SettingsValidator.Validate(AppSettings)` returns validation errors，并强制内置默认模式 ID/名称固定、映射为空。Core defines `IModeFeatureHandler` and `IKeyboardRemappingController`; the Core feature handler is tested with a fake controller, while the App project provides the Win32 implementation.第一版仅注册键位映射处理器。

- [ ] **Step 1: 写默认模式与校验的失败测试**

  添加 `AppSettingsDefaultsTests.CreatesOnlyUnmappedDefaultMode`、`SettingsValidatorTests.RequiresUniqueModeIdsAndDefaultMode`、`SettingsValidatorTests.RejectsEditedDefaultMode`、`SettingsValidatorTests.RejectsDuplicateSourceKeyWithinMode`、`SettingsValidatorTests.AllowsDifferentSourcesToShareTarget`、`KeyStrokeTests.MatchesPhysicalScanAndExtendedFlag` 和 `KeyStrokeTests.FallsBackToVirtualKeyWhenScanUnavailable`。

- [ ] **Step 2: 运行测试确认失败**

  Run: `dotnet test tests/RedmiBookButton.Core.Tests/RedmiBookButton.Core.Tests.csproj --filter "FullyQualifiedName~SettingsValidatorTests|FullyQualifiedName~AppSettingsDefaultsTests"`
  Expected: 新测试因类型或默认实现缺失而失败。

- [ ] **Step 3: 实现模型和校验**

  默认配置只创建不可删除的 `default` 模式，映射列表为空，短按动作初始为 `CycleModes`。校验模式 ID 唯一、默认模式存在、当前活动 ID 有效、阈值大于零、同一模式来源键唯一；允许不同来源键映射到同一目标键。

- [ ] **Step 4: 运行模型测试**

  Run: 同 Step 2。
  Expected: 所有相关测试通过。

---

### Task 3: 实现设置存储、ModeManager 与持久化协调

**Files:**
- Create: `src/RedmiBookButton.Core/Configuration/SettingsStore.cs`
- Create: `src/RedmiBookButton.Core/Modes/ModeManager.cs`
- Create: `src/RedmiBookButton.Core/Modes/ModeCoordinator.cs`
- Create: `src/RedmiBookButton.Core/Modes/KeyboardMappingFeatureHandler.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Configuration/SettingsStoreTests.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Modes/ModeManagerTests.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Modes/ModeCoordinatorTests.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Modes/KeyboardMappingFeatureHandlerTests.cs`

**Interfaces:**

- `SettingsStore.LoadOrDefault(string path) -> SettingsLoadResult`，其中结果包含默认/加载后的 `AppSettings`、可显示的 `Warning` 和 `RequiresExplicitSave`；损坏、默认模式被篡改或不支持的 schema 回退时置为 `true` 并保留原文件。
- `SettingsStore.SaveAtomic(string path, AppSettings settings) -> void`。
- `ModeManager.SelectMode(string modeId) -> ModeApplyResult`；`ModeManager.CycleNext() -> ModeApplyResult`；`ModeApplyResult` 包含 `Applied`、`ActiveMode` 和 `Error`。
- `ModeCoordinator.SelectMode(string modeId) -> ModeSwitchResult`；`ModeCoordinator.CycleNextMode() -> ModeSwitchResult`；`ModeSwitchResult` 包含 `Applied`、`Persisted`、`ActiveMode` 和可显示的 `Warning`。
- `KeyboardMappingFeatureHandler.Apply(ModeProfile mode) -> ModeFeatureResult`；它通过 `IKeyboardRemappingController` 启用映射或进入 drain-only，不直接调用 Win32。

`ModeManager` 按配置数组的顺序循环，先验证目标模式，再应用全部内建处理器，成功后才更新活动模式；处理器失败时尝试恢复旧模式，且不持久化失败切换。`ModeCoordinator` 在模式应用成功后保存 `ActiveModeId`；若保存失败，保留当前会话已应用模式，返回 `Persisted=false` 并显示警告，重启后恢复最近一次成功保存的模式。`RequiresExplicitSave=true` 时不得由模式循环自动写盘，只有用户在设置页明确保存修复后的配置后才恢复自动持久化。`SettingsStore` 使用 `System.Text.Json`，写临时文件后原子替换；缺失、损坏或不支持的 schema 配置返回默认无映射设置及可显示的加载状态，同时保留原文件，不静默降级覆盖。

- [ ] **Step 1: 写存储和模式切换测试**

  添加 `SettingsStoreTests.RoundTripsVersionedSettings`、`SettingsStoreTests.CorruptJsonReturnsDefaultModeWithWarning`、`SettingsStoreTests.UnsupportedSchemaReturnsDefaultAndPreservesOriginal`、`SettingsStoreTests.SaveAtomicFailureDoesNotReplaceExistingFile`、`ModeManagerTests.CycleNextTraversesDefaultAndWraps`、`ModeManagerTests.NoAlternativeModeDoesNotInventAProfile`、`ModeManagerTests.FailedFeatureApplyKeepsPreviousMode`、`ModeCoordinatorTests.SaveFailureKeepsRuntimeModeAndReportsUnsaved`、`ModeCoordinatorTests.ApplyFailureDoesNotPersistTargetMode`、`KeyboardMappingFeatureHandlerTests.EmptyMappingsDisableController`、`KeyboardMappingFeatureHandlerTests.ActiveMappingsEnableController` 和 `KeyboardMappingFeatureHandlerTests.ControllerFailureReturnsFailedResult`。

- [ ] **Step 2: 运行测试确认失败**

  Run: `dotnet test tests/RedmiBookButton.Core.Tests/RedmiBookButton.Core.Tests.csproj --filter "FullyQualifiedName~SettingsStoreTests|FullyQualifiedName~ModeManagerTests|FullyQualifiedName~ModeCoordinatorTests|FullyQualifiedName~KeyboardMappingFeatureHandlerTests"`
  Expected: 新测试失败，直到存储和模式管理器实现完成。

- [ ] **Step 3: 实现 SettingsStore 和 ModeManager**

  `ModeManager` 使用注入的 `IModeFeatureHandler` 列表，第一版只传入键位映射处理器；模式列表只有默认模式时，`CycleNext` 返回未切换结果。`ModeCoordinator` 在应用成功后保存新的活动模式 ID；保存失败时保留当前会话的运行时模式并报告未持久化。配置损坏或 schema 不支持时回退到默认模式但不覆盖原文件；默认模式的 ID、名称和空映射由校验器强制保证。

- [ ] **Step 4: 运行相关测试**

  Run: 同 Step 2。
  Expected: 相关测试通过，且有效配置往返后模式顺序不变。

---

### Task 4: 实现短按/长按状态机

**Files:**
- Create: `src/RedmiBookButton.Core/Input/ShortcutPressStateMachine.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Input/ShortcutPressStateMachineTests.cs`

**Interfaces:**

```csharp
public enum ShortcutActionResult { None, ExecuteShortPress, OpenSettings }
public ShortcutActionResult OnKeyDown(long monotonicMilliseconds);
public ShortcutActionResult OnTimer(long monotonicMilliseconds);
public ShortcutActionResult OnKeyUp(long monotonicMilliseconds);
```

状态机不创建 Timer、不读取墙上时钟；Windows 输入层用单调时钟提供毫秒时间，并只在专用键按住期间启动短周期 Timer。

- [ ] **Step 1: 写短按/长按边界测试**

  添加 `ShortcutPressStateMachineTests.KeyUpBefore800MsExecutesShortPress`、`ShortcutPressStateMachineTests.KeyUpAt800MsIsLongPressEvenIfTimerDelayed`、`ShortcutPressStateMachineTests.TimerAt800MsOpensSettingsOnce`、`ShortcutPressStateMachineTests.LongPressReleaseDoesNotExecuteShortPress`、`ShortcutPressStateMachineTests.RepeatedDownDoesNotResetStartTime` 和 `ShortcutPressStateMachineTests.UnmatchedKeyUpDoesNothing`。

- [ ] **Step 2: 运行测试确认失败**

  Run: `dotnet test tests/RedmiBookButton.Core.Tests/RedmiBookButton.Core.Tests.csproj --filter FullyQualifiedName~ShortcutPressStateMachineTests`
  Expected: 新测试失败，直到状态机实现完成。

- [ ] **Step 3: 实现状态机**

  阈值默认 800 ms；`OnTimer` 达到阈值只返回一次 `OpenSettings`，且 `OnKeyUp` 也要检查单调时间，确保即使 UI Timer 延迟，恰好 800 ms 才收到松开事件仍判为长按。阈值前松开返回 `ExecuteShortPress`；长按松开只重置状态。

- [ ] **Step 4: 运行状态机测试**

  Run: 同 Step 2。
  Expected: 所有边界测试通过。

---

### Task 5: 实现纯键位映射引擎

**Files:**
- Create: `src/RedmiBookButton.Core/Input/KeyboardMappingEngine.cs`
- Test: `tests/RedmiBookButton.Core.Tests/Input/KeyboardMappingEngineTests.cs`

**Interfaces:**

```csharp
public enum KeyTransition { Down, Up }
public sealed record KeyboardInputEvent(KeyStroke Key, KeyTransition Transition, bool IsRepeat);
public sealed record KeyboardOutputEvent(KeyStroke Key, KeyTransition Transition);
public sealed record RemapDecision(bool SuppressOriginal, IReadOnlyList<KeyboardOutputEvent> Outputs);
public RemapDecision KeyboardMappingEngine.Process(KeyboardInputEvent input);
public void KeyboardMappingEngine.ReplaceMappings(IReadOnlyList<KeyMapping> mappings);
public IReadOnlyList<KeyboardOutputEvent> KeyboardMappingEngine.ReleaseAll();
```

引擎不调用 Win32 API；Windows 适配层负责发送 `Outputs`。引擎为每个按下的物理来源键记住按下时对应的目标键，映射表更新后仍以该目标键处理对应的 key-up。不同来源映射到同一目标时用引用计数，最后一个来源松开才释放目标。

- [ ] **Step 1: 写映射引擎失败测试**

  添加 `KeyboardMappingEngineTests.MapsDownAndUpAsAPair`、`KeyboardMappingEngineTests.TwoWaySwapUsesPhysicalSourceOnly`、`KeyboardMappingEngineTests.LeftAndRightModifiersAreDistinct`、`KeyboardMappingEngineTests.CapsLockAsModifierSuppressesOriginalToggleKey`、`KeyboardMappingEngineTests.RepeatDownRepeatsTargetDown`、`KeyboardMappingEngineTests.ProfileChangeWhileHeldReleasesOriginalTarget`、`KeyboardMappingEngineTests.SharedTargetStaysDownUntilAllSourcesRelease`、`KeyboardMappingEngineTests.UnmappedKeyPassesThrough` 和 `KeyboardMappingEngineTests.ReleaseAllEmitsOutstandingKeyUps`。

- [ ] **Step 2: 运行测试确认失败**

  Run: `dotnet test tests/RedmiBookButton.Core.Tests/RedmiBookButton.Core.Tests.csproj --filter FullyQualifiedName~KeyboardMappingEngineTests`
  Expected: 新测试失败，直到引擎实现完成。

- [ ] **Step 3: 实现纯映射状态机**

  `CapsLock → Left Ctrl` 的 key-down 产生 Left Ctrl down、原事件被抑制；对应 key-up 产生 Left Ctrl up。双向映射按物理来源查表一次，不能递归查目标键。

- [ ] **Step 4: 运行映射引擎测试**

  Run: 同 Step 2。
  Expected: 所有映射测试通过。

---

### Task 6: 接入 Raw Input、全局钩子和 SendInput

**Files:**
- Create: `src/RedmiBookButton.App/Input/RawInputHost.cs`
- Create: `src/RedmiBookButton.App/Input/LowLevelKeyboardHook.cs`
- Create: `src/RedmiBookButton.App/Input/SendInputKeyboardSink.cs`
- Create: `src/RedmiBookButton.App/Input/KeyboardRemappingController.cs`
- Test: `tests/RedmiBookButton.App.Tests/Input/KeyboardRemappingControllerTests.cs`

**Interfaces:**

- `RawInputHost` 在专用键状态机产生动作时触发 `Action<ShortcutActionResult> ShortcutActionTriggered`；它是隐藏 WinForms 窗口，不抑制普通输入。
- `KeyboardRemappingController.Process(KeyboardInputEvent input) -> RemapProcessResult` 调用 Core 引擎并通过注入的输出 sink 发送目标事件。
- `KeyboardRemappingController.Enable(mappings)` 启用新映射；`Disable()` 停止新映射并 drain 已按下来源键；`ForceReleaseAll()` 是显式恢复/退出路径。
- `IKeyboardOutputSink.TrySendBatch(events) -> bool` 由 `SendInputKeyboardSink` 实现；`IKeyboardHookControl.Install()/Uninstall()` 由 `LowLevelKeyboardHook` 实现。控制器构造时注入两者，便于 App.Tests 使用 fake。
- `SendInputKeyboardSink` 每次检查 `SendInput` 实际插入数量；未全部插入即返回失败。

- [ ] **Step 1: 编写 App 控制器故障与 drain 测试**

  在 `KeyboardRemappingControllerTests` 中添加 `DisableWithHeldKeyDrainsOldTargetOnSourceUp`、`DrainModePassesNewKeyDown`、`SendInputDownFailurePassesSourceAndDisables`、`SendInputUpFailureAttemptsReleaseAndDisables` 和 `ForceReleaseAllEmitsTargetUpAndUnhooks`，使用 fake hook/output sink。

- [ ] **Step 2: 运行测试确认失败**

  Run: `dotnet test tests/RedmiBookButton.App.Tests/RedmiBookButton.App.Tests.csproj --filter FullyQualifiedName~KeyboardRemappingControllerTests`
  Expected: 新测试失败，直到控制器及 drain/failure 语义实现完成。

- [ ] **Step 3: 实现映射控制器**

  `Enable` 安装钩子并设置活动映射；`Disable` 清空未来映射但保留按下时的来源→目标记录，直到物理 key-up；无映射且无待释放目标时才卸载钩子。显式 `ForceReleaseAll`、挂起恢复、键盘设备移除和退出调用引擎 `ReleaseAll` 并最佳努力发送所有目标 key-up。

  `SendInput` 每批必须确认插入数量完整。key-down 注入失败且没有目标事件送达时，清除该来源的待处理状态、停用映射并让原始 key-down 直通；key-up 注入失败时最佳努力释放目标、停用映射并报告警告。Windows 拒绝所有恢复注入时不能承诺强制清除，但托盘必须提供“禁用映射/释放卡键”入口。

- [ ] **Step 4: 实现 Raw Input 专用键监听**

  在隐藏 WinForms 窗口注册键盘 Raw Input；只将 `VK 0xFF / scan 0x72` 的 down/up 交给状态机。按下时启动 Timer，松开或长按触发后停止。Raw Input 路径不吞掉普通按键。

- [ ] **Step 5: 实现低级键盘钩子和 SendInput 适配器**

  钩子在有消息循环的 UI 线程安装；回调只解析事件并调用控制器，不做文件、日志或 UI 工作。自身注入事件带唯一 `dwExtraInfo` 标记并跳过；未映射/ drain-only 的新事件调用 `CallNextHookEx`。`SendInputKeyboardSink` 返回真实插入结果供控制器走失败策略。

- [ ] **Step 6: 运行 App 测试并做隔离硬件验证**

  Run: `dotnet test tests/RedmiBookButton.App.Tests/RedmiBookButton.App.Tests.csproj --filter FullyQualifiedName~KeyboardRemappingControllerTests`
  Expected: 控制器单元测试通过。

  手工验证：默认模式下专用键可短按/长按识别，并确认没有残留原厂默认动作；若发现默认动作，暂停发布并先对精确的 `VK 0xFF / scan 0x72` 屏蔽方式单独验证。启用 Profile 1 时验证 Caps Lock/Left Ctrl 互换；切模式时按住来源键直到松开才释放旧目标；未映射键直通、自注入不递归、退出/显式禁用可释放所有目标键。首次验证不同时启用 PowerToys Keyboard Manager；若本机已安装，确认默认模式不干扰它，映射模式显示冲突提示，不把两者同时重映射作为通过标准。

---

### Task 7: 完成托盘、设置界面和模式 OSD

**Files:**
- Create: `src/RedmiBookButton.App/Program.cs`
- Create: `src/RedmiBookButton.App/Tray/TrayApplicationContext.cs`
- Create: `src/RedmiBookButton.App/UI/SettingsForm.cs`
- Create: `src/RedmiBookButton.App/UI/KeyMappingEditorControl.cs`
- Create: `src/RedmiBookButton.App/UI/KeyCatalog.cs`
- Create: `src/RedmiBookButton.App/UI/ModeToastForm.cs`
- Create: `src/RedmiBookButton.App/Startup/StartupRegistrationService.cs`

**Interfaces:**

- Core `ModeCoordinator.CycleNextMode()` / `SelectMode(string modeId)` return `ModeSwitchResult(Applied, Persisted, ActiveMode, Warning)`.
- `TrayApplicationContext.OpenSettings()` activates the single settings window.
- `ModeToastForm.ShowModeResult(ModeSwitchResult result)` shows applied/saved status without activating the window.

- [ ] **Step 1: 实现托盘生命周期**

  使用 `ApplicationContext` 与 `NotifyIcon`；托盘菜单至少包含打开设置、当前模式、切换到默认模式、释放卡键和退出。切换默认模式走 drain-only 配对；显式“释放卡键”和退出时调用控制器 `ForceReleaseAll`，最佳努力发送所有目标 key-up 后卸载钩子。

- [ ] **Step 2: 实现模式协调**

  短按动作 `CycleModes` 调用 Core `ModeCoordinator.CycleNextMode()`；功能应用失败时保留旧模式且不保存。应用成功后原子保存新的 `ActiveModeId` 并通知 OSD；若保存失败，保留当前会话已应用模式，显示“未保存”警告，重启后恢复最近一次成功写入的模式。

- [ ] **Step 3: 实现设置界面**

  长按打开单实例设置窗体。允许新增/重命名/删除用户模式、通过 `KeyCatalog` 下拉选择来源键与目标键、选择短按动作和调整长按阈值；第一版 key catalog 至少包含字母/数字、功能键、导航键、Caps Lock 和左右 Ctrl/Alt/Shift，并按当前键盘布局生成物理 scan/extended 值。默认模式不可改名、不可删除且映射为空。映射来源键重复时阻止保存并显示原因。若加载状态为 `RequiresExplicitSave`，设置页说明原文件已保留且需用户显式保存修复配置后才写入新 schema。

- [ ] **Step 4: 实现无焦点 OSD**

  OSD 使用无边框、半透明、置顶且不激活的窗体，默认在主屏幕底部中央显示约 1.2 秒；显示模式名称和成功/失败状态。

- [ ] **Step 5: 加入外部映射器提示与可选登录启动**

  活动模式包含键位映射时显示 PowerToys Keyboard Manager 等工具可能冲突的提示；不自动关闭或修改其他软件。登录启动默认关闭，打开后仅写当前用户启动项。

- [ ] **Step 6: 手工验证交互**

  验证短按只切换模式、长按只打开一个设置窗口、OSD 不抢焦点、模式手动选择立即生效、配置重启后保留；启用登录启动前由用户在设置中主动勾选。

---

### Task 8: 集成验收与发布准备

**Files:**
- Modify: `README.md`
- Modify: `docs/superpowers/specs/2026-12-31-redmi-book-button-design.md`（仅在实现中发现与已审阅设计不符时更新并说明）
- Modify: `docs/superpowers/plans/2026-12-31-redmi-book-button-development-plan.md`（勾选已完成步骤）

- [ ] **Step 1: 运行完整自动化验证**

  Run: `dotnet test RedmiBookButton.sln -c Release`
  Expected: Core 与 Windows App 控制器单元测试全部通过。

  Run: `dotnet build src/RedmiBookButton.App/RedmiBookButton.App.csproj -c Release`
  Expected: WinForms App 编译成功且无新增警告。

- [ ] **Step 2: 手工按验收矩阵验证**

  测试默认档、Profile 1 双向互换、Profile 2 Ctrl/Alt 互换、切换时修饰键被按住、Caps Lock 状态、重复按键、长短按阈值、外部钩子提示、配置损坏、钩子启动失败和退出清理。

- [ ] **Step 3: 更新使用说明并选择发布方式**

  README 记录构建/运行、配置文件位置、默认档轮换、外部重映射工具冲突及管理员/安全桌面限制。发布优先提供小体积框架依赖包，并明确需要当前受支持的 .NET Windows Desktop Runtime；自包含包作为可选项，不自动安装或启用登录启动。

## 执行前提

- 设计规格已由用户审阅；本计划完成审阅后才能开始代码实现。
- .NET SDK 尚未安装；安装前需取得用户明确许可。
- 当前用户会话中的实际按键测试需在用户允许并可观察的情况下进行。
- 不提交或推送 Git 更改，除非用户明确要求。
