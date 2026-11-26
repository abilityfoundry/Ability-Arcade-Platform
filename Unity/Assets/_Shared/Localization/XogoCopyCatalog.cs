using System.Collections.Generic;

/// <summary>
/// Every player-facing string, in table-entry order: en, zh-Hans, zh-Hant, ja, es.
/// Shared by the VR project and the Flat shell. The editor generator writes these
/// into Unity String Tables; runtime English
/// fallback also reads this so Play Mode still has copy before tables exist.
/// </summary>
public static class XogoCopyCatalog
{
    public static readonly string[] LocaleCodes = { "en", "zh-Hans", "zh-Hant", "ja", "es" };

    public static readonly string[] LocaleNativeNames =
    {
        "English", "简体中文", "繁體中文", "日本語", "Español"
    };

    public static readonly Dictionary<string, string[]> Entries = new Dictionary<string, string[]>
    {
        { XogoCopyKeys.PressAny, new[] {
            "Press any button you can use as main button...",
            "请按一下你能用的主按钮……",
            "請按一下你能用的主按鈕……",
            "メインボタンに使うボタンを押してください…",
            "Pulsa el botón que puedas usar como principal…" } },
        { XogoCopyKeys.Done, new[] { "Done", "完成", "完成", "完了", "Listo" } },
        { XogoCopyKeys.HoldPrefix, new[] { "Hold ", "按住 ", "按住 ", "長押し ", "Mantén pulsado " } },
        { XogoCopyKeys.HoldSuffix, new[] {
            " as long as you comfortably can",
            "，按到感觉舒适为止，不必勉强",
            "，按到感覺舒適為止，不必勉強",
            " を無理のない長さだけ押し続けてください",
            " todo el tiempo que te resulte cómodo" } },
        { XogoCopyKeys.ReleaseHint, new[] {
            "You can now release the button",
            "现在可以松开按钮了",
            "現在可以放開按鈕了",
            "ボタンを離しても大丈夫です",
            "Ya puedes soltar el botón" } },
        { XogoCopyKeys.HoldRetry, new[] {
            "Please hold a little longer",
            "请再按久一点",
            "請再按久一點",
            "もう少し長く押してください",
            "Mantén pulsado un poco más" } },
        { XogoCopyKeys.DoubleTapPrefix, new[] { "Double tap ", "连按两下 ", "連按兩下 ", "素早く2回押す：", "Pulsa dos veces " } },
        { XogoCopyKeys.AnotherButton, new[] {
            "1. Press another button if available",
            "1. 如果还有第二个按钮，请按一下",
            "1. 如果還有第二個按鈕，請按一下",
            "1. ほかにボタンがあれば押してください",
            "1. Si tienes otro botón, púlsalo" } },
        { XogoCopyKeys.SkipHoldPrefix, new[] { "2. Hold ", "2. 按住 ", "2. 按住 ", "2. 長押し ", "2. Mantén pulsado " } },
        { XogoCopyKeys.SkipHoldSuffix, new[] { " to skip", " 跳过这一步", " 跳過這一步", " でスキップ", " para saltar" } },
        { XogoCopyKeys.SkipDoublePrefix, new[] { "2. Double click ", "2. 连按两下 ", "2. 連按兩下 ", "2. 素早く2回押す：", "2. Pulsa dos veces " } },
        { XogoCopyKeys.Another, new[] { "Another", "另一个", "另一個", "別のボタン", "Otro" } },
        { XogoCopyKeys.Skip, new[] { "Skip", "跳过", "跳過", "スキップ", "Saltar" } },
        { XogoCopyKeys.AllSet, new[] { "All set!", "设置完成！", "設定完成！", "準備完了！", "¡Listo!" } },
        { XogoCopyKeys.ContinuePrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.ContinueSuffix, new[] { " to continue", " 继续", " 繼續", " で続ける", " para continuar" } },
        { XogoCopyKeys.Step, new[] { "Step {0}/{1}", "步骤 {0}/{1}", "步驟 {0}/{1}", "ステップ {0}/{1}", "Paso {0}/{1}" } },

        { XogoCopyKeys.TutorialNextPrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.TutorialNextSuffix, new[] { " to go next", " 到下一项", " 到下一項", " で次へ", " para ir al siguiente" } },
        { XogoCopyKeys.TutorialBackDoublePrefix, new[] { "Double click ", "连按两下 ", "連按兩下 ", "素早く2回押す：", "Pulsa dos veces " } },
        { XogoCopyKeys.TutorialBackDoubleSuffix, new[] { " to go back", " 返回上一项", " 返回上一項", " で戻る", " para volver" } },
        { XogoCopyKeys.TutorialBackPressPrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.TutorialBackPressSuffix, new[] { " to go back", " 返回上一项", " 返回上一項", " で戻る", " para volver" } },
        { XogoCopyKeys.TutorialConfirmHoldPrefix, new[] { "Hold ", "按住 ", "按住 ", "長押し ", "Mantén pulsado " } },
        { XogoCopyKeys.TutorialConfirmHoldSuffix, new[] { " to confirm", " 确认", " 確認", " で決定", " para confirmar" } },
        { XogoCopyKeys.TutorialConfirmDoublePrefix, new[] { "Double click ", "连按两下 ", "連按兩下 ", "素早く2回押す：", "Pulsa dos veces " } },
        { XogoCopyKeys.TutorialConfirmDoubleSuffix, new[] { " to confirm", " 确认", " 確認", " で決定", " para confirmar" } },
        { XogoCopyKeys.TutorialConfirmPressPrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.TutorialConfirmPressSuffix, new[] { " to confirm", " 确认", " 確認", " で決定", " para confirmar" } },

        { XogoCopyKeys.MenuGames, new[] { "Games", "游戏", "遊戲", "ゲーム", "Juegos" } },
        { XogoCopyKeys.MenuSettings, new[] { "Settings", "设置", "設定", "設定", "Ajustes" } },
        { XogoCopyKeys.MenuQuit, new[] { "Quit", "退出", "結束", "終了", "Salir" } },
        { XogoCopyKeys.CloudyGarden, new[] { "Cloudy Garden", "云中花园", "雲中花園", "クラウディガーデン", "Jardín nublado" } },
        { XogoCopyKeys.MusicCafe, new[] { "Music Cafe", "音乐咖啡馆", "音樂咖啡館", "ミュージックカフェ", "Café musical" } },
        { XogoCopyKeys.MonsterMash, new[] { "Monster Mash", "怪物工坊", "怪物工坊", "モンスターマッシュ", "Taller de monstruos" } },
        { XogoCopyKeys.EndlessRunner, new[] { "Endless Runner", "无尽跑酷", "無盡跑酷", "エンドレスランナー", "Carrera infinita" } },
        { XogoCopyKeys.WorldTour, new[] { "World Tour", "环球之旅", "環球之旅", "ワールドツアー", "Gira mundial" } },
        { XogoCopyKeys.Back, new[] { "Back", "返回", "返回", "戻る", "Volver" } },
        { XogoCopyKeys.Recalibrate, new[] { "Set up my buttons again", "重新设置按钮", "重新設定按鈕", "ボタンを設定し直す", "Configurar mis botones otra vez" } },
        { XogoCopyKeys.YesQuit, new[] { "Yes, quit", "是，退出", "是，結束", "はい、終了する", "Sí, salir" } },
        { XogoCopyKeys.NoGoBack, new[] { "No, go back", "不，返回", "不，返回", "いいえ、戻る", "No, volver" } },
        { XogoCopyKeys.Language, new[] { "Language: {0}", "语言：{0}", "語言：{0}", "言語：{0}", "Idioma: {0}" } },
        { XogoCopyKeys.LanguageTitle, new[] { "Language", "语言", "語言", "言語", "Idioma" } },
        { XogoCopyKeys.StatusNoScene, new[] {
            "This game has no scene assigned yet.",
            "这个游戏还没有指定场景。",
            "這個遊戲還沒有指定場景。",
            "このゲームにはシーンがまだありません。",
            "Este juego aún no tiene una escena." } },
        { XogoCopyKeys.StatusNotInBuild, new[] {
            "\"{0}\" is not part of this build yet.",
            "「{0}」还没有加入这个版本。",
            "「{0}」還沒有加入這個版本。",
            "「{0}」はこのビルドにまだ入っていません。",
            "\"{0}\" aún no forma parte de esta versión." } },
        { XogoCopyKeys.StatusQuitWebGL, new[] {
            "Close the browser tab to quit.",
            "请关闭浏览器标签页退出。",
            "請關閉瀏覽器分頁結束。",
            "終了するにはブラウザのタブを閉じてください。",
            "Cierra la pestaña del navegador para salir." } },
        { XogoCopyKeys.StatusQuitEditor, new[] {
            "Quit works in a build, not in the editor.",
            "退出只在导出的版本里有效，编辑器里不行。",
            "結束只在匯出的版本裡有效，編輯器裡不行。",
            "終了はビルドでのみ有効です。エディタでは使えません。",
            "Salir funciona en una build, no en el editor." } },

        { XogoCopyKeys.SchemeSwitchPrefix, new[] { "1. Press ", "1. 再按一次 ", "1. 再按一次 ", "1. もう一度 ", "1. Pulsa " } },
        { XogoCopyKeys.SchemeSwitchSuffix, new[] {
            " again for button setup",
            " 设置按钮",
            " 設定按鈕",
            " でボタン設定",
            " otra vez: botones" } },
        { XogoCopyKeys.SchemeStandard, new[] {
            "2. Anything else: keyboard, controller or mouse",
            "2. 按其他键：键盘、手柄或鼠标",
            "2. 按其他鍵：鍵盤、手把或滑鼠",
            "2. ほかのキー：キーボード・コントローラー・マウス",
            "2. Otra tecla: teclado, mando o ratón" } },
        { XogoCopyKeys.SchemeSwitchLabel, new[] { "Buttons", "按钮", "按鈕", "ボタン", "Botones" } },
        { XogoCopyKeys.SchemeStandardLabel, new[] { "Keyboard", "键盘", "鍵盤", "キーボード", "Teclado" } },
        { XogoCopyKeys.HintPointer, new[] { "Point and click", "指向并点击", "指向並點擊", "ポイントしてクリック", "Apunta y haz clic" } },
        { XogoCopyKeys.StatusUseArrows, new[] {
            "Use the arrow keys to move and Enter to choose.",
            "用方向键移动，用回车选择。",
            "用方向鍵移動，用 Enter 選擇。",
            "矢印キーで移動、Enter で選びます。",
            "Usa las flechas para moverte y Enter para elegir." } },
        { XogoCopyKeys.StatusUseDpad, new[] {
            "Use the D-pad to move and A to choose.",
            "用十字键移动，用 A 选择。",
            "用十字鍵移動，用 A 選擇。",
            "十字キーで移動、A で選びます。",
            "Usa la cruceta para moverte y A para elegir." } },
        { XogoCopyKeys.StatusRescue, new[] {
            "Press {0} again to set it up as your button.",
            "再按一次 {0}，把它设为你的按钮。",
            "再按一次 {0}，把它設為你的按鈕。",
            "{0} をもう一度押すと、あなたのボタンに設定します。",
            "Pulsa {0} otra vez para usarlo como tu botón." } },

        { XogoCopyKeys.LoadingPreparing, new[] {
            "Preparing game…", "正在准备游戏……", "正在準備遊戲……", "ゲームを準備しています…", "Preparando el juego…" } },
        { XogoCopyKeys.LoadingDownloading, new[] {
            "Downloading game…", "正在下载游戏……", "正在下載遊戲……", "ゲームをダウンロードしています…", "Descargando el juego…" } },
        { XogoCopyKeys.LoadingStarting, new[] {
            "Starting game…", "正在启动游戏……", "正在啟動遊戲……", "ゲームを開始しています…", "Iniciando el juego…" } },
        { XogoCopyKeys.LoadingFailed, new[] {
            "The game could not be loaded. Please try again.",
            "游戏无法加载，请重试。",
            "遊戲無法載入，請重試。",
            "ゲームを読み込めませんでした。もう一度お試しください。",
            "No se pudo cargar el juego. Inténtalo de nuevo." } },

        { XogoCopyKeys.HintMovePrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.HintMoveSuffix, new[] { " to move", " 移动", " 移動", " で移動", " para moverte" } },
        { XogoCopyKeys.HintBackDoublePrefix, new[] { "Press twice ", "连按两下 ", "連按兩下 ", "素早く2回押す：", "Pulsa dos veces " } },
        { XogoCopyKeys.HintBackDoubleSuffix, new[] { " to go back", " 返回", " 返回", " で戻る", " para volver" } },
        { XogoCopyKeys.HintBackPressPrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.HintBackPressSuffix, new[] { " to go back", " 返回", " 返回", " で戻る", " para volver" } },
        { XogoCopyKeys.HintChooseHoldPrefix, new[] { "Hold ", "按住 ", "按住 ", "長押し ", "Mantén pulsado " } },
        { XogoCopyKeys.HintChooseHoldSuffix, new[] { " to choose", " 选择", " 選擇", " で選ぶ", " para elegir" } },
        { XogoCopyKeys.HintChooseDoublePrefix, new[] { "Press twice ", "连按两下 ", "連按兩下 ", "素早く2回押す：", "Pulsa dos veces " } },
        { XogoCopyKeys.HintChooseDoubleSuffix, new[] { " to choose", " 选择", " 選擇", " で選ぶ", " para elegir" } },
        { XogoCopyKeys.HintChoosePressPrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.HintChoosePressSuffix, new[] { " to choose", " 选择", " 選擇", " で選ぶ", " para elegir" } },

        { XogoCopyKeys.MashTime, new[] { "Time:{0}", "时间：{0}", "時間：{0}", "時間：{0}", "Tiempo:{0}" } },
        { XogoCopyKeys.MashAttempts, new[] { "Attempts:{0}", "次数：{0}", "次數：{0}", "回数：{0}", "Intentos:{0}" } },
        { XogoCopyKeys.MashReward, new[] { "Reward:{0} Xogold", "奖励：{0} Xogold", "獎勵：{0} Xogold", "報酬：{0} Xogold", "Recompensa:{0} Xogold" } },
        { XogoCopyKeys.MashXogold, new[] { "{0} Xogold", "{0} Xogold", "{0} Xogold", "{0} Xogold", "{0} Xogold" } },
        { XogoCopyKeys.MashNowMix, new[] { "Now Mix!", "现在搅拌！", "現在攪拌！", "まぜましょう！", "¡Mezcla ahora!" } },
        { XogoCopyKeys.MashMixConfirm, new[] {
            "Press confirm to mix a potion in the Cauldron!",
            "按确认，在锅里调制药水！",
            "按確認，在鍋裡調製藥水！",
            "決定を押して、大鍋でポーションを作りましょう！",
            "Pulsa confirmar para mezclar una poción en el caldero." } },
        { XogoCopyKeys.MashChooseAnother, new[] {
            "Choose and press confirm again to select another ingredient!",
            "再选一种材料，然后按确认！",
            "再選一種材料，然後按確認！",
            "もう一つの材料を選んで決定を押してください！",
            "Elige y pulsa confirmar otra vez para otro ingrediente." } },
        { XogoCopyKeys.MashUseIt, new[] { "Use it!", "用它！", "用它！", "使おう！", "¡Úsala!" } },
        { XogoCopyKeys.MashUsePotion, new[] {
            "Press confirm to transform the monster with your potion!",
            "按确认，用药水改变怪物！",
            "按確認，用藥水改變怪物！",
            "決定を押して、ポーションでモンスターを変化させましょう！",
            "Pulsa confirmar para transformar al monstruo con tu poción." } },
        { XogoCopyKeys.MashStartOver, new[] { "Start Over!", "重新开始！", "重新開始！", "やり直そう！", "¡Empezar de nuevo!" } },
        { XogoCopyKeys.MashStartOverHint, new[] {
            "Press confirm to start the game again!",
            "按确认，重新开始这一关！",
            "按確認，重新開始這一關！",
            "決定を押して、ゲームをやり直しましょう！",
            "Pulsa confirmar para empezar de nuevo." } },
        { XogoCopyKeys.MashChooseIngredient, new[] {
            "Choose an Ingredient and press confirm!",
            "选一种材料，然后按确认！",
            "選一種材料，然後按確認！",
            "材料を選んで決定を押してください！",
            "Elige un ingrediente y pulsa confirmar." } },
        { XogoCopyKeys.MashLevelFinished, new[] { "Level Finished", "关卡完成", "關卡完成", "レベルクリア", "Nivel completado" } },
        { XogoCopyKeys.MashNextLevel, new[] { "Next Level", "下一关", "下一關", "次のレベル", "Siguiente nivel" } },
        { XogoCopyKeys.MashReplay, new[] { "Replay", "重玩", "重玩", "リプレイ", "Repetir" } },
        { XogoCopyKeys.MashQuit, new[] { "Quit", "退出", "結束", "終了", "Salir" } },
        { XogoCopyKeys.MashQuitGame, new[] { "Quit Game", "退出游戏", "結束遊戲", "ゲーム終了", "Salir del juego" } },
        { XogoCopyKeys.MashTarget, new[] { "Target", "目标", "目標", "目標", "Objetivo" } },
        { XogoCopyKeys.MashEasyOn, new[] { "Easy Mode:On", "简单模式：开", "簡單模式：開", "かんたんモード：オン", "Modo fácil: sí" } },
        { XogoCopyKeys.MashEasyOff, new[] { "Easy Mode:Off", "简单模式：关", "簡單模式：關", "かんたんモード：オフ", "Modo fácil: no" } },
        { XogoCopyKeys.MashYourMonster, new[] { "Your Monster", "你的怪物", "你的怪物", "あなたのモンスター", "Tu monstruo" } },

        { "item.red", new[] { "Red", "红色", "紅色", "赤", "Rojo" } },
        { "item.black", new[] { "Black", "黑色", "黑色", "黒", "Negro" } },
        { "item.blue", new[] { "Blue", "蓝色", "藍色", "青", "Azul" } },
        { "item.jelly", new[] { "Jelly", "果冻", "果凍", "ゼリー", "Gelatina" } },
        { "item.exit", new[] { "Exit", "出门", "出門", "出口", "Salida" } },
        { "item.start_over", new[] { "Start Over", "重新开始", "重新開始", "やり直し", "Empezar de nuevo" } },
        { "item.green_herb", new[] { "Green Herb", "绿草", "綠草", "緑のハーブ", "Hierba verde" } },
        { "item.red_jelly", new[] { "Red Jelly", "红色果冻", "紅色果凍", "赤いゼリー", "Gelatina roja" } },
        { "item.blue_jelly", new[] { "Blue Jelly", "蓝色果冻", "藍色果凍", "青いゼリー", "Gelatina azul" } },
        { "item.black_jelly", new[] { "Black Jelly", "黑色果冻", "黑色果凍", "黒いゼリー", "Gelatina negra" } },
        { "item.white_jelly", new[] { "White Jelly", "白色果冻", "白色果凍", "白いゼリー", "Gelatina blanca" } },
        { "item.yellow_jelly", new[] { "Yellow Jelly", "黄色果冻", "黃色果凍", "黄色いゼリー", "Gelatina amarilla" } },
        { "item.your_monster", new[] { "Your Monster", "你的怪物", "你的怪物", "あなたのモンスター", "Tu monstruo" } },

        { XogoCopyKeys.SitStill, new[] {
            "Please sit still in a comfortable way",
            "请用舒服的姿势坐着别动",
            "請用舒服的姿勢坐好不要動",
            "楽な姿勢のまま、動かないでください",
            "Quédate quieto de forma cómoda" } },
        { XogoCopyKeys.HeadMaxAttempts, new[] {
            "Maximum attempts reached, starting with average calibration...",
            "已达最大次数，将用平均值开始校准……",
            "已達最大次數，將用平均值開始校正……",
            "試行回数の上限です。平均値で校正を始めます…",
            "Máximo de intentos. Empezamos con la media…" } },
        { XogoCopyKeys.HeadThanks, new[] {
            "Thank you, starting the game...",
            "谢谢，即将开始游戏……",
            "謝謝，即將開始遊戲……",
            "ありがとうございます。ゲームを始めます…",
            "Gracias. Empezamos el juego…" } },
        { XogoCopyKeys.Return, new[] { "Return", "返回", "返回", "戻る", "Volver" } },
        { XogoCopyKeys.Enter, new[] { "Enter", "进入", "進入", "入る", "Entrar" } },
        { XogoCopyKeys.ContrastOn, new[] {
            "High Contrast:\nON", "高对比度：\n开", "高對比：\n開", "ハイコントラスト：\nオン", "Alto contraste:\nSÍ" } },
        { XogoCopyKeys.ContrastOff, new[] {
            "High Contrast:\nOFF", "高对比度：\n关", "高對比：\n關", "ハイコントラスト：\nオフ", "Alto contraste:\nNO" } },
        { XogoCopyKeys.FocusOn, new[] {
            "Focus Mode:\nON", "专注模式：\n开", "專注模式：\n開", "フォーカス：\nオン", "Modo foco:\nSÍ" } },
        { XogoCopyKeys.FocusOff, new[] {
            "Focus Mode:\nOFF", "专注模式：\n关", "專注模式：\n關", "フォーカス：\nオフ", "Modo foco:\nNO" } },
        { XogoCopyKeys.NarratorOn, new[] {
            "Narrator:\nON", "旁白：\n开", "旁白：\n開", "ナレーター：\nオン", "Narrador:\nSÍ" } },
        { XogoCopyKeys.NarratorOff, new[] {
            "Narrator:\nOFF", "旁白：\n关", "旁白：\n關", "ナレーター：\nオフ", "Narrador:\nNO" } },
        { XogoCopyKeys.RayOn, new[] {
            "Ray:\nON", "射线：\n开", "射線：\n開", "レイ：\nオン", "Rayo:\nSÍ" } },
        { XogoCopyKeys.RayOff, new[] {
            "Ray:\nOFF", "射线：\n关", "射線：\n關", "レイ：\nオフ", "Rayo:\nNO" } },
        { XogoCopyKeys.ReadTextOn, new[] {
            "Read text aloud:\nON", "朗读文字：\n开", "朗讀文字：\n開", "テキスト読み上げ：\nオン", "Leer texto:\nSÍ" } },
        { XogoCopyKeys.ReadTextOff, new[] {
            "Read text aloud:\nOFF", "朗读文字：\n关", "朗讀文字：\n關", "テキスト読み上げ：\nオフ", "Leer texto:\nNO" } },
        { XogoCopyKeys.ReadInstructions, new[] {
            "Read instructions", "朗读提示", "朗讀提示", "説明を読み上げる", "Leer instrucciones" } },
        { XogoCopyKeys.PrimaryButton, new[] {
            "main button", "主按钮", "主按鈕", "メインボタン", "botón principal" } },
        { XogoCopyKeys.RunnerPressIcon, new[] {
            "Press {0} to start", "按 {0} 开始", "按 {0} 開始", "{0} でスタート", "Pulsa {0} para empezar" } },
        { XogoCopyKeys.RunnerPressAny, new[] {
            "Press any button to start", "按任意按钮开始", "按任意按鈕開始", "どれかのボタンでスタート", "Pulsa cualquier botón para empezar" } },
        { XogoCopyKeys.RunnerWelcome, new[] {
            "Welcome to Endless Runner!", "欢迎来到无尽跑酷！", "歡迎來到無盡跑酷！", "エンドレスランナーへようこそ！", "¡Bienvenido a Carrera infinita!" } },
        { XogoCopyKeys.RunnerWelcomeDesc, new[] {
            "In this endless adventure, you need to control the cart to move forward and collect coins.",
            "在这段不停的旅程里，控制小车前进并收集金币。",
            "在這段不停的旅程裡，控制小車前進並收集金幣。",
            "止まらない冒険です。カートを操作して進み、コインを集めましょう。",
            "En esta aventura continua, controla el carro para avanzar y recoger monedas." } },
        { XogoCopyKeys.RunnerPressIconGame, new[] {
            "Press {0} to start the game", "按 {0} 开始游戏", "按 {0} 開始遊戲", "{0} でゲーム開始", "Pulsa {0} para empezar el juego" } },
        { XogoCopyKeys.RunnerPressAnyGame, new[] {
            "Press any button to start the game", "按任意按钮开始游戏", "按任意按鈕開始遊戲", "どれかのボタンでゲーム開始", "Pulsa cualquier botón para empezar el juego" } },
        { XogoCopyKeys.RunnerHealth, new[] { "Health: {0}", "生命：{0}", "生命：{0}", "体力：{0}", "Salud: {0}" } },
        { XogoCopyKeys.RunnerScore, new[] { "Score: {0}", "分数：{0}", "分數：{0}", "スコア：{0}", "Puntos: {0}" } },
        { XogoCopyKeys.RunnerWater, new[] { "Water: {0}", "水分：{0}", "水分：{0}", "水：{0}", "Agua: {0}" } },
        { XogoCopyKeys.MusicGood, new[] { "Good Hit!", "不错！", "不錯！", "いいね！", "¡Bien!" } },
        { XogoCopyKeys.MusicGreat, new[] { "Great Hit!", "很好！", "很好！", "すごい！", "¡Genial!" } },
        { XogoCopyKeys.MusicPerfect, new[] { "Perfect Hit!", "完美！", "完美！", "パーフェクト！", "¡Perfecto!" } },
        { XogoCopyKeys.MusicMiss, new[] { "Miss!", "错过了！", "錯過了！", "ミス！", "¡Fallaste!" } },
        // Short labels beside the timing bands; the pop-up after a hit uses MusicGood etc.
        { XogoCopyKeys.MusicZonePerfect, new[] { "Perfect", "完美", "完美", "パーフェクト", "Perfecto" } },
        { XogoCopyKeys.MusicZoneGreat, new[] { "Great", "很好", "很好", "すごい", "Genial" } },
        { XogoCopyKeys.MusicZoneGood, new[] { "Good", "不错", "不錯", "いいね", "Bien" } },
        { XogoCopyKeys.MusicSqueeze, new[] { "Squeeze!", "挤一挤！", "擠一擠！", "しぼって！", "¡Exprime!" } },
        { XogoCopyKeys.MusicSqueezeHint, new[] {
            "Press the button at the correct time to squeeze out the juice",
            "请在合适的时机按按钮，把果汁挤出来",
            "請在合適的時機按按鈕，把果汁擠出來",
            "ちょうどよいタイミングでボタンを押して、ジュースをしぼりましょう",
            "Pulsa el botón en el momento justo para exprimir el jugo" } },
        { XogoCopyKeys.Recenter, new[] { "Recenter", "重新对准", "重新對準", "位置を戻す", "Recentrar" } },
        { XogoCopyKeys.Guest, new[] { "Guest", "访客", "訪客", "ゲスト", "Invitado" } },
        { XogoCopyKeys.User, new[] { "User", "用户", "使用者", "ユーザー", "Usuario" } },
        { XogoCopyKeys.GuestMode, new[] { "Guest Mode", "访客模式", "訪客模式", "ゲストモード", "Modo invitado" } },
        { XogoCopyKeys.SignIn, new[] { "Sign In/ Sign Up", "登录 / 注册", "登入 / 註冊", "ログイン / 登録", "Entrar / Registrarse" } },
        { XogoCopyKeys.Email, new[] { "Email", "邮箱", "電子郵件", "メール", "Correo" } },
        { XogoCopyKeys.SelectAccount, new[] { "Select Your Account", "选择账号", "選擇帳號", "アカウントを選ぶ", "Elige tu cuenta" } },
        { XogoCopyKeys.Confirm, new[] { "Confirm", "确认", "確認", "決定", "Confirmar" } },
        { XogoCopyKeys.Close, new[] { "Close", "关闭", "關閉", "閉じる", "Cerrar" } },
        { XogoCopyKeys.Delete, new[] { "Delete", "删除", "刪除", "削除", "Borrar" } },
        { XogoCopyKeys.Backspace, new[] { "Backspace", "退格", "退格", "バックスペース", "Borrar" } },
        { XogoCopyKeys.Start, new[] { "Start", "开始", "開始", "スタート", "Empezar" } },
        { XogoCopyKeys.Yes, new[] { "Yes", "是", "是", "はい", "Sí" } },
        { XogoCopyKeys.No, new[] { "No", "否", "否", "いいえ", "No" } },
        { XogoCopyKeys.ValidEmail, new[] {
            "Please enter a valid email.",
            "请输入有效的邮箱。",
            "請輸入有效的電子郵件。",
            "有効なメールアドレスを入力してください。",
            "Escribe un correo válido." } },
        { XogoCopyKeys.CaretakerEmail, new[] {
            "This email is associated with a caretaker account. Please use a different email.",
            "这个邮箱属于看护人账号，请换一个邮箱。",
            "這個電子郵件屬於照顧者帳號，請換一個。",
            "このメールはケア担当のアカウントです。別のメールを使ってください。",
            "Este correo pertenece a una cuenta de cuidador. Usa otro." } },
        { XogoCopyKeys.SendingEmail, new[] { "Sending email...", "正在发送邮件……", "正在傳送郵件……", "メールを送信しています…", "Enviando el correo…" } },
        { XogoCopyKeys.EmailError, new[] { "Error checking email: {0}", "检查邮箱出错：{0}", "檢查電子郵件出錯：{0}", "メール確認エラー：{0}", "Error al comprobar el correo: {0}" } },
        { XogoCopyKeys.LoginSent, new[] {
            "Login request sent! Check your email.",
            "登录请求已发送，请查看邮箱。",
            "登入請求已送出，請查看電子郵件。",
            "ログインリクエストを送りました。メールを確認してください。",
            "Petición enviada. Revisa tu correo." } },
        { XogoCopyKeys.LoginTokenMissing, new[] {
            "Error: Login token not received.",
            "错误：没有收到登录令牌。",
            "錯誤：沒有收到登入憑證。",
            "エラー：ログイントークンを受け取れていません。",
            "Error: no se recibió el token." } },
        { XogoCopyKeys.LoginErrorPrefix, new[] { "Error: {0}", "错误：{0}", "錯誤：{0}", "エラー：{0}", "Error: {0}" } },

        { "menu.setting", new[] { "Setting", "设置", "設定", "設定", "Ajustes" } },
        { "menu.exit", new[] { "Exit", "退出", "結束", "終了", "Salir" } },
        { "menu.accessibility", new[] { "Accessibility", "无障碍", "無障礙", "アクセシビリティ", "Accesibilidad" } },
        { "menu.calibration", new[] { "Calibration", "校准", "校正", "キャリブレーション", "Calibración" } },
        { "menu.arvr", new[] { "AR/VR", "AR/VR", "AR/VR", "AR/VR", "AR/VR" } },
        { "menu.arvr_spaced", new[] { "AR/ VR", "AR/VR", "AR/VR", "AR/VR", "AR/VR" } },
        { "menu.arvr_switch", new[] { "AR VR Switch", "AR/VR 切换", "AR/VR 切換", "AR/VR切替", "Cambiar AR/VR" } },
        { "menu.game", new[] { "Game", "游戏", "遊戲", "ゲーム", "Juego" } },
        { "menu.more", new[] { "More...", "更多……", "更多……", "もっと…", "Más…" } },
        { "menu.store", new[] { "Store", "商店", "商店", "ストア", "Tienda" } },
        { "menu.endless_short", new[] { "Endless", "无尽跑酷", "無盡跑酷", "エンドレス", "Infinita" } },
        { "menu.music_cafe_lc", new[] { "Music cafe", "音乐咖啡馆", "音樂咖啡館", "ミュージックカフェ", "Café musical" } },
        { "menu.street", new[] { "Street", "街道", "街道", "ストリート", "Calle" } },
        { "menu.street_dawn", new[] { "Street Dawn", "黎明街道", "黎明街道", "夜明けの通り", "Calle al amanecer" } },
        { "menu.house", new[] { "House", "房子", "房子", "ハウス", "Casa" } },
        { "menu.apartment", new[] { "Apartment", "公寓", "公寓", "アパート", "Piso" } },
        { "menu.adventure_drive", new[] { "Adventure Drive", "冒险驾驶", "冒險駕駛", "アドベンチャードライブ", "Aventura" } },
        { XogoCopyKeys.XogoldHud, new[] { "Xogold: {0}", "Xogold：{0}", "Xogold：{0}", "Xogold：{0}", "Xogold: {0}" } },
        { "menu.gold_label", new[] { "Gold:", "金币：", "金幣：", "ゴールド：", "Oro:" } },
        { "nav.last_page", new[] { "Last Page", "上一页", "上一頁", "前のページ", "Página anterior" } },
        { "nav.next_page", new[] { "Next Page", "下一页", "下一頁", "次のページ", "Página siguiente" } },
        { "nav.grid_setting", new[] { "Grid Setting", "网格设置", "網格設定", "グリッド設定", "Cuadrícula" } },
        { "settings.raise", new[] { "Raise Height", "升高视角", "升高視角", "視点を上げる", "Subir altura" } },
        { "settings.lower", new[] { "Lower Height", "降低视角", "降低視角", "視点を下げる", "Bajar altura" } },
        { "settings.zoom_in", new[] { "Zoom In", "放大", "放大", "ズームイン", "Acercar" } },
        { "settings.zoom_out", new[] { "Zoom Out", "缩小", "縮小", "ズームアウト", "Alejar" } },
        { "settings.zoom_out_lc", new[] { "Zoom out", "缩小", "縮小", "ズームアウト", "Alejar" } },
        { "settings.reposition", new[] { "Reposition", "重新定位", "重新定位", "位置を直す", "Repositionar" } },
        { "settings.focus_mode", new[] { "Focus Mode", "专注模式", "專注模式", "フォーカス", "Modo foco" } },
        { "settings.high_contrast", new[] { "High Contrast Mode", "高对比度模式", "高對比模式", "ハイコントラスト", "Alto contraste" } },
        { "world.answer", new[] { "Answer", "回答", "回答", "答え", "Respuesta" } },
        { "runner.distance", new[] { "Distance", "距离", "距離", "距離", "Distancia" } },
        { "runner.jump", new[] { "Jump", "跳跃", "跳躍", "ジャンプ", "Saltar" } },
        { XogoCopyKeys.CannotShoot, new[] { "Cannot shoot", "不能射击", "不能射擊", "撃てません", "No puedes disparar" } },
        { XogoCopyKeys.CannotLane, new[] { "Cannot switch lanes", "不能换道", "不能換道", "レーンを変えられません", "No puedes cambiar de carril" } },
        { "garden.press_rain", new[] { "Press button to make it rain", "按按钮让它下雨", "按按鈕讓它下雨", "ボタンを押して雨を降らせる", "Pulsa para que llueva" } },
        { "garden.levels", new[] { "Levels", "关卡", "關卡", "レベル", "Niveles" } },
        { "garden.level_1", new[] { "Level 1", "第 1 关", "第 1 關", "レベル 1", "Nivel 1" } },
        { "garden.level_2", new[] { "Level 2", "第 2 关", "第 2 關", "レベル 2", "Nivel 2" } },
        { "garden.level_3", new[] { "Level 3", "第 3 关", "第 3 關", "レベル 3", "Nivel 3" } },
        { "garden.level_4", new[] { "Level 4", "第 4 关", "第 4 關", "レベル 4", "Nivel 4" } },
        { XogoCopyKeys.CloudPressPrefix, new[] { "Press ", "按 ", "按 ", "押す：", "Pulsa " } },
        { XogoCopyKeys.CloudClickPrefix, new[] { "Click ", "点 ", "點 ", "クリック：", "Pulsa " } },
        { XogoCopyKeys.CloudSuffix, new[] { " to control cloud", " 控制云", " 控制雲", " で雲を動かす", " para mover la nube" } },
        { XogoCopyKeys.RainHoldPrefix, new[] { "Hold ", "按住 ", "按住 ", "長押し ", "Mantén pulsado " } },
        { XogoCopyKeys.RainDoublePrefix, new[] { "Double click ", "连按两下 ", "連按兩下 ", "素早く2回押す：", "Pulsa dos veces " } },
        { XogoCopyKeys.RainClickPrefix, new[] { "Click ", "点 ", "點 ", "クリック：", "Pulsa " } },
        { XogoCopyKeys.RainSuffix, new[] { " to make it rain", " 让它下雨", " 讓它下雨", " で雨を降らせる", " para que llueva" } },
        { "calibration.narrator_ask", new[] {
            "Do you want to play with narrator?",
            "要用旁白一起玩吗？",
            "要用旁白一起玩嗎？",
            "ナレーターをつけて遊びますか？",
            "¿Quieres jugar con narrador?" } },
        { "calibration.press_to_skip", new[] { "Press to skip", "按一下跳过", "按一下跳過", "押してスキップ", "Pulsa para saltar" } },
        { "calibration.option_1", new[] { "Option 1", "选项 1", "選項 1", "オプション 1", "Opción 1" } },
        { "calibration.option_2", new[] { "Option 2", "选项 2", "選項 2", "オプション 2", "Opción 2" } },
        { "calibration.option_3", new[] { "Option 3", "选项 3", "選項 3", "オプション 3", "Opción 3" } },
        { "calibration.hold_same", new[] {
            "Please hold the same button",
            "请按住同一个按钮",
            "請按住同一個按鈕",
            "同じボタンを押し続けてください",
            "Mantén pulsado el mismo botón" } },
        { "calibration.double_tap_same", new[] {
            "Please double tap that button",
            "请连按两下那个按钮",
            "請連按兩下那個按鈕",
            "そのボタンを素早く2回押してください",
            "Pulsa dos veces ese botón" } },
        { "calibration.skip_or_another", new[] {
            "If available, press another button, or press the same button to skip",
            "如果有第二个按钮就按一下，或者按同一个按钮跳过",
            "如果有第二個按鈕就按一下，或按同一個按鈕跳過",
            "ほかのボタンがあれば押すか、同じボタンでスキップ",
            "Si tienes otro botón, púlsalo. Si no, pulsa el mismo para saltar" } },
        { "calibration.play_with_narrator", new[] { "Play with narrator", "用旁白玩", "用旁白玩", "ナレーターあり", "Jugar con narrador" } },
        { "calibration.play_without_narrator", new[] { "Play without narrator", "不用旁白玩", "不用旁白玩", "ナレーターなし", "Jugar sin narrador" } },
        { "runner.jump_title", new[] { "Jump to Avoid Obstacles", "跳跃躲开障碍", "跳躍躲開障礙", "ジャンプして障害を避ける", "Salta para evitar obstáculos" } },
        { "runner.jump_desc", new[] {
            "When you encounter obstacles, you can jump to avoid them.",
            "碰到障碍时，可以跳起来躲开。",
            "碰到障礙時，可以跳起來躲開。",
            "障害が来たらジャンプして避けましょう。",
            "Cuando haya obstáculos, salta para evitarlos." } },
        { "runner.jump_instruction", new[] { "Press {jump} to jump", "按 {jump} 跳跃", "按 {jump} 跳躍", "{jump} でジャンプ", "Pulsa {jump} para saltar" } },
        { "runner.coins_title", new[] { "Collect Coins", "收集金币", "收集金幣", "コインを集める", "Recoge monedas" } },
        { "runner.coins_desc", new[] {
            "Collecting coins gives you points. Try to collect as many coins as possible!",
            "收集金币可以加分。尽量多收集！",
            "收集金幣可以加分。盡量多收集！",
            "コインを集めると得点になります。できるだけ集めましょう！",
            "Las monedas dan puntos. ¡Recoge todas las que puedas!" } },
        { "runner.coins_instruction", new[] {
            "Move over coins to collect them automatically",
            "从金币上经过就会自动收集",
            "從金幣上經過就會自動收集",
            "コインの上を通ると自動で取れます",
            "Pasa por las monedas para recogerlas" } },
        { "runner.lane_title", new[] { "Switch Lanes to Avoid", "换道躲开", "換道躲開", "レーンを変えて避ける", "Cambia de carril" } },
        { "runner.lane_desc", new[] {
            "When you can't jump, you can switch lanes to avoid obstacles.",
            "不能跳的时候，可以换到另一条道躲开障碍。",
            "不能跳的時候，可以換到另一條道躲開障礙。",
            "ジャンプできないときは、レーンを変えて避けましょう。",
            "Si no puedes saltar, cambia de carril para evitar obstáculos." } },
        { "runner.lane_instruction", new[] { "Press {laneswitch} to switch lanes", "按 {laneswitch} 换道", "按 {laneswitch} 換道", "{laneswitch} でレーン変更", "Pulsa {laneswitch} para cambiar de carril" } },
        { "runner.shoot_title", new[] { "Shoot Enemies", "射击敌人", "射擊敵人", "敵を撃つ", "Dispara a los enemigos" } },
        { "runner.shoot_desc", new[] {
            "Shooting UFOs gives you extra points.",
            "打中飞碟可以额外加分。",
            "打中飛碟可以額外加分。",
            "UFOを撃つと追加得点です。",
            "Disparar a los OVNIs da puntos extra." } },
        { "runner.shoot_instruction", new[] { "Press {shoot} to shoot", "按 {shoot} 射击", "按 {shoot} 射擊", "{shoot} で撃つ", "Pulsa {shoot} para disparar" } },
        { "runner.combine_title", new[] { "Combine Actions", "组合动作", "組合動作", "動きを組み合わせる", "Combina acciones" } },
        { "runner.combine_desc", new[] {
            "Combine jumping, lane switching, and shooting to get higher scores!",
            "把跳跃、换道和射击组合起来，可以得到更高分！",
            "把跳躍、換道和射擊組合起來，可以得到更高分！",
            "ジャンプ、レーン変更、射撃を組み合わせて高得点を目指しましょう！",
            "¡Combina salto, cambio de carril y disparos para más puntos!" } },
        { "runner.combine_instruction", new[] { "Use all actions flexibly", "灵活使用所有动作", "靈活使用所有動作", "すべての操作を柔軟に使いましょう", "Usa todas las acciones" } },
        { "common.continue", new[] { "Continue", "继续", "繼續", "続ける", "Continuar" } },

        { "music.intro_level", new[] { "Intro Level", "入门关", "入門關", "入門レベル", "Nivel de introducción" } },
        { "music.do_re_mi", new[] { "Do Re Mi", "哆来咪", "哆來咪", "ドレミの歌", "Do, re, mi" } },
        { "music.london_bridge", new[] { "London\nBridge", "伦敦桥", "倫敦橋", "ロンドン橋", "El puente\nde Londres" } },
        { "music.little_star", new[] { "Little\nStar", "小星星", "小星星", "きらきら星", "Estrellita" } },
        { "music.amazing_grace", new[] { "Amazing\nGrace", "奇异恩典", "奇異恩典", "アメイジング・グレイス", "Sublime\ngracia" } },
        { "hud.adjust_headset", new[] { "Adjust\nHeadset", "调整头显", "調整頭戴裝置", "ヘッドセット調整", "Ajustar\nvisor" } },
        { "hud.game_instructions", new[] { "Game\nInstructions", "游戏说明", "遊戲說明", "遊び方", "Instrucciones" } },
        { "aac.food", new[] { "Food", "食物", "食物", "食べ物", "Alimentos" } },
        { "aac.meal", new[] { "Meal", "正餐", "正餐", "食事", "Comida" } },
        { "aac.snacks", new[] { "Snacks", "零食", "零食", "おやつ", "Aperitivos" } },
        { "aac.fruits", new[] { "Fruits", "水果", "水果", "果物", "Frutas" } },
        { "aac.drink", new[] { "Drink", "饮料", "飲料", "飲み物", "Bebida" } },
        { "aac.apple", new[] { "Apple", "苹果", "蘋果", "りんご", "Manzana" } },
        { "aac.banana", new[] { "Banana", "香蕉", "香蕉", "バナナ", "Plátano" } },
        { "aac.berry", new[] { "Berry", "莓果", "莓果", "ベリー", "Bayas" } },
        { "aac.grape", new[] { "Grape", "葡萄", "葡萄", "ぶどう", "Uvas" } },
        { "aac.orange", new[] { "Orange", "橙子", "柳橙", "オレンジ", "Naranja" } },
        { "aac.chips", new[] { "Chips", "薯片", "洋芋片", "ポテトチップス", "Patatas fritas" } },
        { "aac.chocolate", new[] { "Chocolate", "巧克力", "巧克力", "チョコレート", "Chocolate" } },
        { "aac.cookies", new[] { "Cookies", "饼干", "餅乾", "クッキー", "Galletas" } },
        { "aac.nuts", new[] { "Nuts", "坚果", "堅果", "ナッツ", "Frutos secos" } },
        { "aac.juice", new[] { "Juice", "果汁", "果汁", "ジュース", "Zumo" } },
        { "aac.soda", new[] { "Soda", "汽水", "汽水", "ソーダ", "Refresco" } },
        { "aac.water", new[] { "Water", "水", "水", "水", "Agua" } },
        { "aac.help", new[] { "Help", "帮帮我", "幫幫我", "助けて", "Ayuda" } },
        { "aac.restroom", new[] { "Restroom", "洗手间", "洗手間", "トイレ", "Baño" } },

        { "locale.en", new[] { "English", "English", "English", "English", "English" } },
        { "locale.zh-Hans", new[] { "简体中文", "简体中文", "简体中文", "简体中文", "简体中文" } },
        { "locale.zh-Hant", new[] { "繁體中文", "繁體中文", "繁體中文", "繁體中文", "繁體中文" } },
        { "locale.ja", new[] { "日本語", "日本語", "日本語", "日本語", "日本語" } },
        { "locale.es", new[] { "Español", "Español", "Español", "Español", "Español" } },
    };

    /// <summary>
    /// Scene inspector copy that does not match the catalog English exactly.
    /// </summary>
    public static readonly Dictionary<string, string> EnglishAliases =
        new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "Press another button (If available)", XogoCopyKeys.AnotherButton },
            { "That was very short - try holding a little longer", XogoCopyKeys.HoldRetry },
            { "Squeeze!", XogoCopyKeys.MusicSqueeze },
            { "Press the button at the correct time to squeeze out the juice", XogoCopyKeys.MusicSqueezeHint },
            { "Game Instruction", "hud.game_instructions" },
        };

    public static string English(string key)
    {
        if (Entries.TryGetValue(key, out var row) && row.Length > 0)
        {
            return row[0];
        }
        return key;
    }
}
