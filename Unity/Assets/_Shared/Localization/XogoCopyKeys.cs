/// <summary>
/// Every player-facing copy key, defined once for both the VR and the Flat
/// shell. Platform <c>XogoCopy.Key</c> derives from this, so call sites keep
/// using <c>XogoCopy.Key.Something</c>.
/// </summary>
public abstract class XogoCopyKeys
{
    public const string PressAny = "calibration.press_any";
    public const string Done = "calibration.done";
    public const string HoldPrefix = "calibration.hold_prefix";
    public const string HoldSuffix = "calibration.hold_suffix";
    public const string ReleaseHint = "calibration.release_hint";
    public const string HoldRetry = "calibration.hold_retry";
    public const string DoubleTapPrefix = "calibration.double_tap_prefix";
    public const string AnotherButton = "calibration.another_button";
    public const string SkipHoldPrefix = "calibration.skip_hold_prefix";
    public const string SkipHoldSuffix = "calibration.skip_suffix";
    public const string SkipDoublePrefix = "calibration.skip_double_prefix";
    public const string Another = "calibration.another";
    public const string Skip = "calibration.skip";
    public const string AllSet = "calibration.all_set";
    public const string ContinuePrefix = "calibration.continue_prefix";
    public const string ContinueSuffix = "calibration.continue_suffix";
    public const string Step = "calibration.step";
    public const string SitStill = "calibration.sit_still";
    public const string HeadMaxAttempts = "calibration.head_max_attempts";
    public const string HeadThanks = "calibration.head_thanks";

    public const string TutorialNextPrefix = "tutorial.next_prefix";
    public const string TutorialNextSuffix = "tutorial.next_suffix";
    public const string TutorialBackDoublePrefix = "tutorial.back_double_prefix";
    public const string TutorialBackDoubleSuffix = "tutorial.back_double_suffix";
    public const string TutorialBackPressPrefix = "tutorial.back_press_prefix";
    public const string TutorialBackPressSuffix = "tutorial.back_press_suffix";
    public const string TutorialConfirmHoldPrefix = "tutorial.confirm_hold_prefix";
    public const string TutorialConfirmHoldSuffix = "tutorial.confirm_hold_suffix";
    public const string TutorialConfirmDoublePrefix = "tutorial.confirm_double_prefix";
    public const string TutorialConfirmDoubleSuffix = "tutorial.confirm_double_suffix";
    public const string TutorialConfirmPressPrefix = "tutorial.confirm_press_prefix";
    public const string TutorialConfirmPressSuffix = "tutorial.confirm_press_suffix";

    public const string MenuGames = "menu.games";
    public const string MenuSettings = "menu.settings";
    public const string MenuQuit = "menu.quit";
    public const string CloudyGarden = "menu.cloudy_garden";
    public const string MusicCafe = "menu.music_cafe";
    public const string MonsterMash = "menu.monster_mash";
    public const string EndlessRunner = "menu.endless_runner";
    public const string WorldTour = "menu.world_tour";
    public const string Back = "menu.back";
    public const string Recalibrate = "menu.recalibrate";
    public const string YesQuit = "menu.yes_quit";
    public const string NoGoBack = "menu.no_go_back";
    public const string Language = "menu.language";
    public const string LanguageTitle = "menu.language_title";
    public const string Return = "menu.return";
    public const string Enter = "menu.enter";
    public const string StatusNoScene = "menu.status.no_scene";
    public const string StatusNotInBuild = "menu.status.not_in_build";
    public const string StatusQuitWebGL = "menu.status.quit_webgl";
    public const string StatusQuitEditor = "menu.status.quit_editor";

    public const string SchemeSwitchPrefix = "calibration.scheme_switch_prefix";
    public const string SchemeSwitchSuffix = "calibration.scheme_switch_suffix";
    public const string SchemeStandard = "calibration.scheme_standard";
    public const string SchemeSwitchLabel = "calibration.scheme_switch_label";
    public const string SchemeStandardLabel = "calibration.scheme_standard_label";
    public const string HintPointer = "hint.pointer";
    public const string StatusUseArrows = "menu.status.use_arrows";
    public const string StatusUseDpad = "menu.status.use_dpad";
    public const string StatusRescue = "menu.status.rescue";

    public const string LoadingPreparing = "loading.preparing";
    public const string LoadingDownloading = "loading.downloading";
    public const string LoadingStarting = "loading.starting";
    public const string LoadingFailed = "loading.failed";

    public const string HintMovePrefix = "hint.move_prefix";
    public const string HintMoveSuffix = "hint.move_suffix";
    public const string HintBackDoublePrefix = "hint.back_double_prefix";
    public const string HintBackDoubleSuffix = "hint.back_double_suffix";
    public const string HintBackPressPrefix = "hint.back_press_prefix";
    public const string HintBackPressSuffix = "hint.back_press_suffix";
    public const string HintChooseHoldPrefix = "hint.choose_hold_prefix";
    public const string HintChooseHoldSuffix = "hint.choose_hold_suffix";
    public const string HintChooseDoublePrefix = "hint.choose_double_prefix";
    public const string HintChooseDoubleSuffix = "hint.choose_double_suffix";
    public const string HintChoosePressPrefix = "hint.choose_press_prefix";
    public const string HintChoosePressSuffix = "hint.choose_press_suffix";

    public const string ContrastOn = "settings.contrast_on";
    public const string ContrastOff = "settings.contrast_off";
    public const string FocusOn = "settings.focus_on";
    public const string FocusOff = "settings.focus_off";
    public const string NarratorOn = "settings.narrator_on";
    public const string NarratorOff = "settings.narrator_off";
    public const string RayOn = "settings.ray_on";
    public const string RayOff = "settings.ray_off";
    public const string ReadTextOn = "settings.read_text_on";
    public const string ReadTextOff = "settings.read_text_off";
    public const string ReadInstructions = "calibration.read_instructions";
    public const string PrimaryButton = "calibration.primary_button";

    public const string MashTime = "mash.time";
    public const string MashAttempts = "mash.attempts";
    public const string MashReward = "mash.reward";
    public const string MashXogold = "mash.xogold";
    public const string MashNowMix = "mash.now_mix";
    public const string MashMixConfirm = "mash.mix_confirm";
    public const string MashChooseAnother = "mash.choose_another";
    public const string MashUseIt = "mash.use_it";
    public const string MashUsePotion = "mash.use_potion";
    public const string MashStartOver = "mash.start_over";
    public const string MashStartOverHint = "mash.start_over_hint";
    public const string MashChooseIngredient = "mash.choose_ingredient";
    public const string MashLevelFinished = "mash.level_finished";
    public const string MashNextLevel = "mash.next_level";
    public const string MashReplay = "mash.replay";
    public const string MashQuit = "mash.quit";
    public const string MashQuitGame = "mash.quit_game";
    public const string MashTarget = "mash.target";
    public const string MashEasyOn = "mash.easy_on";
    public const string MashEasyOff = "mash.easy_off";
    public const string MashYourMonster = "mash.your_monster";

    public const string RunnerPressIcon = "runner.press_icon";
    public const string RunnerPressAny = "runner.press_any";
    public const string RunnerWelcome = "runner.welcome";
    public const string RunnerWelcomeDesc = "runner.welcome_desc";
    public const string RunnerPressIconGame = "runner.press_icon_game";
    public const string RunnerPressAnyGame = "runner.press_any_game";
    public const string RunnerHealth = "runner.health";
    public const string RunnerScore = "runner.score";
    public const string RunnerWater = "runner.water";

    public const string MusicGood = "music.good";
    public const string MusicGreat = "music.great";
    public const string MusicPerfect = "music.perfect";
    public const string MusicMiss = "music.miss";
    public const string MusicSqueeze = "music.squeeze";
    public const string MusicSqueezeHint = "music.squeeze_hint";
    public const string MusicZonePerfect = "music.zone_perfect";
    public const string MusicZoneGreat = "music.zone_great";
    public const string MusicZoneGood = "music.zone_good";

    public const string Recenter = "tts.recenter";
    public const string Guest = "login.guest";
    public const string User = "login.user";
    public const string GuestMode = "login.guest_mode";
    public const string SignIn = "login.sign_in";
    public const string Email = "login.email";
    public const string SelectAccount = "login.select_account";
    public const string Confirm = "login.confirm";
    public const string Close = "login.close";
    public const string Delete = "login.delete";
    public const string Backspace = "login.backspace";
    public const string Start = "login.start";
    public const string Yes = "login.yes";
    public const string No = "login.no";
    public const string ValidEmail = "login.valid_email";
    public const string CaretakerEmail = "login.caretaker";
    public const string SendingEmail = "login.sending";
    public const string EmailError = "login.email_error";
    public const string LoginSent = "login.sent";
    public const string LoginTokenMissing = "login.token_missing";
    public const string LoginErrorPrefix = "login.error_prefix";

    public const string CloudPressPrefix = "garden.cloud_press_prefix";
    public const string CloudClickPrefix = "garden.cloud_click_prefix";
    public const string CloudSuffix = "garden.cloud_suffix";
    public const string RainHoldPrefix = "garden.rain_hold_prefix";
    public const string RainDoublePrefix = "garden.rain_double_prefix";
    public const string RainClickPrefix = "garden.rain_click_prefix";
    public const string RainSuffix = "garden.rain_suffix";

    public const string CannotShoot = "runner.cannot_shoot";
    public const string CannotLane = "runner.cannot_lane";
    public const string XogoldHud = "menu.xogold_hud";
}
