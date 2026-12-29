using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

internal static class Lang
{
	public static readonly string[] Codes = {
		"ko", "en", "en-AU", "de", "ja", "zh-Hant", "zh-Hans", "ru",
		"fr", "it", "es", "nl", "sv", "no", "da", "fi",
		"cs", "sk", "pl", "hu", "pt"
	};

	public static readonly string[] Names = {
		"한국어", "English", "Australian English", "Deutsch", "日本語", "繁體中文", "简体中文", "Русский",
		"Français", "Italiano", "Español", "Nederlands", "Svenska", "Norsk", "Dansk", "Suomi",
		"Čeština", "Slovenčina", "Polski", "Magyar", "Português"
	};

	private static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]>();
	private static readonly Dictionary<string, string[]> Errors = new Dictionary<string, string[]>();

	public static string Code = "en-AU";

	[DllImport("kernel32.dll")]
	private static extern ushort GetUserDefaultUILanguage();

	public static void Load()
	{
		try
		{
			string mapped = FromCulture(ReadOsCulture());
			Code = mapped ?? "en-AU";
		}
		catch
		{
			Code = "en-AU";
		}
	}

	public static void Set(string code)
	{
		Code = Known(code) ? code : "en-AU";
	}

	public static int Index
	{
		get
		{
			for (int i = 0; i < Codes.Length; i++)
				if (Codes[i] == Code) return i;
			return IndexOf("en-AU");
		}
	}

	public static string CodeAt(int index)
	{
		if (index < 0 || index >= Codes.Length) return "en-AU";
		return Codes[index];
	}

	public static string T(string key)
	{
		string[] row;
		if (!Text.TryGetValue(key, out row)) return key;
		return row[Index];
	}

	public static string Translate(string message)
	{
		if (string.IsNullOrEmpty(message) || Code == "ko") return message;
		string[] row;
		if (Errors.TryGetValue(message, out row)) return row[Index];
		if (message.StartsWith("옵션 해제 실패 "))
			return T("err-options-off") + message.Substring("옵션 해제 실패 ".Length);
		if (message.EndsWith(" 이 이 프로그램 것이 아니라서 지우지 않았습니다."))
			return message.Substring(0, message.Length - " 이 이 프로그램 것이 아니라서 지우지 않았습니다.".Length) + T("err-not-ours");
		if (message.StartsWith("트레이너 안의 패치 파일을 찾지 못했습니다: "))
			return T("err-pack") + message.Substring("트레이너 안의 패치 파일을 찾지 못했습니다: ".Length);
		if (message.StartsWith("Gui2\\"))
			return T("err-gui-missing") + message;
		return message;
	}

	private static bool Known(string code)
	{
		for (int i = 0; i < Codes.Length; i++)
			if (Codes[i] == code) return true;
		return false;
	}

	private static CultureInfo ReadOsCulture()
	{
		try
		{
			ushort lang = GetUserDefaultUILanguage();
			if (lang != 0) return new CultureInfo(lang);
		}
		catch
		{
		}
		CultureInfo ui = CultureInfo.CurrentUICulture;
		if (ui == null || string.IsNullOrEmpty(ui.Name)) throw new InvalidOperationException("os language");
		return ui;
	}

	private static int IndexOf(string code)
	{
		for (int i = 0; i < Codes.Length; i++)
			if (Codes[i] == code) return i;
		return 0;
	}

	private static string FromCulture(CultureInfo culture)
	{
		if (culture == null) return null;
		string name = culture.Name;
		string two = culture.TwoLetterISOLanguageName;
		if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(two)) return null;
		if (name.Equals("en-AU", StringComparison.OrdinalIgnoreCase) || name.Equals("en-NZ", StringComparison.OrdinalIgnoreCase))
			return "en-AU";
		if (two.Equals("en", StringComparison.OrdinalIgnoreCase)) return "en";
		if (name.Equals("zh-TW", StringComparison.OrdinalIgnoreCase) || name.Equals("zh-HK", StringComparison.OrdinalIgnoreCase) || name.Equals("zh-MO", StringComparison.OrdinalIgnoreCase) || name.StartsWith("zh-Hant", StringComparison.OrdinalIgnoreCase))
			return "zh-Hant";
		if (two.Equals("zh", StringComparison.OrdinalIgnoreCase)) return "zh-Hans";
		if (two.Equals("nb", StringComparison.OrdinalIgnoreCase) || two.Equals("nn", StringComparison.OrdinalIgnoreCase)) return "no";
		for (int i = 0; i < Codes.Length; i++)
			if (Codes[i] == two || Codes[i] == name) return Codes[i];
		return null;
	}

	static Lang()
	{
		Add("lang",
			"언어", "Language", "Language", "Sprache", "言語", "語言", "语言", "Язык",
			"Langue", "Lingua", "Idioma", "Taal", "Språk", "Språk", "Sprog", "Kieli",
			"Jazyk", "Jazyk", "Język", "Nyelv", "Idioma");
		Add("eula-title",
			"사용권 계약", "License agreement", "License agreement", "Lizenzvereinbarung", "使用許諾契約", "使用授權合約", "使用许可协议", "Лицензионное соглашение",
			"Contrat de licence", "Contratto di licenza", "Acuerdo de licencia", "Licentieovereenkomst", "Licensavtal", "Lisensavtale", "Licensaftale", "Käyttöoikeussopimus",
			"Licenční smlouva", "Licenčná zmluva", "Umowa licencyjna", "Licencszerződés", "Contrato de licença");
		Add("eula-accept",
			"동의", "Accept", "Accept", "Zustimmen", "同意する", "同意", "同意", "Принять",
			"Accepter", "Accetta", "Aceptar", "Accepteren", "Godkänn", "Godta", "Acceptér", "Hyväksy",
			"Přijmout", "Prijať", "Akceptuj", "Elfogadom", "Aceitar");
		Add("eula-decline",
			"거부", "Decline", "Decline", "Ablehnen", "拒否する", "拒絕", "拒绝", "Отклонить",
			"Refuser", "Rifiuta", "Rechazar", "Weigeren", "Avvisa", "Avslå", "Afvis", "Hylkää",
			"Odmítnout", "Odmietnuť", "Odrzuć", "Elutasítom", "Recusar");
		Add("eula-body",
			"이 프로그램은 정상적으로 구매해 소유한 Soldier of Fortune: Payback 설치본을 위한 것입니다.\r\n\r\n이 프로그램을 사용하면서 발생하는 법적 책임은 당신에게 있습니다. 프로그램은 있는 그대로 제공됩니다. 사용으로 생기는 손해, 데이터 손실, 게임 파일의 변경에 대해 만든 사람은 책임을 지지 않습니다.\r\n\r\n동의해야 이 프로그램을 사용할 수 있습니다.",
			"This program is for a legally owned copy of Soldier of Fortune: Payback.\r\n\r\nAny legal responsibility that arises from using this program is yours. The program is provided as is. The author accepts no liability for damage, data loss, or changes to game files that result from using it.\r\n\r\nYou must accept this agreement to use the program.",
			"This program is for a legally owned copy of Soldier of Fortune: Payback.\r\n\r\nAny legal responsibility that arises from using this program is yours. The program is provided as is. The author accepts no liability for damage, data loss, or changes to game files that result from using it.\r\n\r\nYou must accept this agreement to use the program.",
			"Dieses Programm ist für eine rechtmäßig erworbene Kopie von Soldier of Fortune: Payback.\r\n\r\nDie rechtliche Verantwortung, die aus der Nutzung dieses Programms entsteht, liegt bei Ihnen. Das Programm wird ohne Gewähr bereitgestellt. Der Autor haftet nicht für Schäden, Datenverlust oder Änderungen an Spieldateien, die durch die Nutzung entstehen.\r\n\r\nSie müssen dieser Vereinbarung zustimmen, um das Programm zu verwenden.",
			"このプログラムは、正規に所有している Soldier of Fortune: Payback 向けです。\r\n\r\nこのプログラムの使用によって生じる法的責任は、あなたにあります。プログラムはそのまま提供されます。使用によって生じた損害、データの消失、ゲームファイルの変更について、作者は責任を負いません。\r\n\r\nプログラムを使うには、この契約に同意する必要があります。",
			"本程式僅供合法擁有的 Soldier of Fortune: Payback 使用。\r\n\r\n使用本程式所產生的法律責任由你承擔。程式按現況提供。對於因使用而造成的損害、資料遺失或遊戲檔案變更，作者不負擔責任。\r\n\r\n必須同意本合約才能使用本程式。",
			"本程序仅供合法拥有的 Soldier of Fortune: Payback 使用。\r\n\r\n使用本程序所产生的法律责任由你承担。程序按现状提供。对于因使用而造成的损害、数据丢失或游戏文件变更，作者不承担责任。\r\n\r\n必须同意本协议才能使用本程序。",
			"Эта программа предназначена для законно приобретённой копии Soldier of Fortune: Payback.\r\n\r\nЮридическая ответственность, возникающая при использовании этой программы, лежит на вас. Программа предоставляется как есть. Автор не отвечает за ущерб, потерю данных или изменения игровых файлов, вызванные использованием.\r\n\r\nЧтобы пользоваться программой, нужно принять это соглашение.",
			"Ce programme est destiné à une copie légalement acquise de Soldier of Fortune: Payback.\r\n\r\nToute responsabilité juridique liée à l'utilisation de ce programme vous incombe. Le programme est fourni tel quel. L'auteur n'accepte aucune responsabilité pour les dommages, la perte de données ou les modifications des fichiers du jeu résultant de son utilisation.\r\n\r\nVous devez accepter cet accord pour utiliser le programme.",
			"Questo programma è destinato a una copia legalmente acquistata di Soldier of Fortune: Payback.\r\n\r\nOgni responsabilità legale derivante dall'uso di questo programma è tua. Il programma è fornito così com'è. L'autore non risponde di danni, perdita di dati o modifiche ai file di gioco causati dall'uso.\r\n\r\nDevi accettare questo accordo per usare il programma.",
			"Este programa es para una copia legalmente adquirida de Soldier of Fortune: Payback.\r\n\r\nCualquier responsabilidad legal que surja del uso de este programa es tuya. El programa se ofrece tal cual. El autor no acepta responsabilidad por daños, pérdida de datos o cambios en los archivos del juego derivados de su uso.\r\n\r\nDebes aceptar este acuerdo para usar el programa.",
			"Dit programma is bedoeld voor een wettig verkregen exemplaar van Soldier of Fortune: Payback.\r\n\r\nElke juridische aansprakelijkheid die ontstaat door het gebruik van dit programma ligt bij u. Het programma wordt geleverd zoals het is. De maker aanvaardt geen aansprakelijkheid voor schade, gegevensverlies of wijzigingen aan spelbestanden door het gebruik.\r\n\r\nU moet deze overeenkomst accepteren om het programma te gebruiken.",
			"Det här programmet är avsett för ett lagligt ägt exemplar av Soldier of Fortune: Payback.\r\n\r\nAllt juridiskt ansvar som uppstår när du använder programmet är ditt. Programmet tillhandahålls i befintligt skick. Upphovspersonen ansvarar inte för skador, dataförlust eller ändringar av spelfiler som följer av användningen.\r\n\r\nDu måste godkänna avtalet för att använda programmet.",
			"Dette programmet er ment for en lovlig eid kopi av Soldier of Fortune: Payback.\r\n\r\nAlt juridisk ansvar som oppstår ved bruk av programmet, er ditt. Programmet leveres som det er. Opphavspersonen har ikke ansvar for skade, datatap eller endringer i spillfiler som følger av bruken.\r\n\r\nDu må godta avtalen for å bruke programmet.",
			"Dette program er beregnet til en lovligt ejet kopi af Soldier of Fortune: Payback.\r\n\r\nEthvert juridisk ansvar, der opstår ved brug af programmet, er dit. Programmet leveres, som det er. Ophavsmanden hæfter ikke for skader, datatab eller ændringer af spilfiler som følge af brugen.\r\n\r\nDu skal acceptere aftalen for at bruge programmet.",
			"Tämä ohjelma on tarkoitettu laillisesti omistettuun Soldier of Fortune: Payback -kopioon.\r\n\r\nOhjelman käytöstä syntyvä oikeudellinen vastuu on sinulla. Ohjelma tarjotaan sellaisenaan. Tekijä ei vastaa käytöstä aiheutuvista vahingoista, tietojen katoamisesta tai pelitiedostojen muutoksista.\r\n\r\nOhjelman käyttö edellyttää tämän sopimuksen hyväksymistä.",
			"Tento program je určen pro legálně vlastněnou kopii hry Soldier of Fortune: Payback.\r\n\r\nVeškerá právní odpovědnost vzniklá používáním tohoto programu je na vás. Program se poskytuje tak, jak je. Autor nenese odpovědnost za škody, ztrátu dat ani změny herních souborů způsobené používáním.\r\n\r\nProgram můžete používat jen po přijetí této smlouvy.",
			"Tento program je určený pre legálne vlastnenú kópiu hry Soldier of Fortune: Payback.\r\n\r\nAkékoľvek právne následky, ktoré vzniknú používaním tohto programu, sú na vás. Program sa poskytuje tak, ako je. Autor nezodpovedá za škody, stratu údajov ani zmeny herných súborov spôsobené používaním.\r\n\r\nProgram môžete používať až po prijatí tejto zmluvy.",
			"Ten program jest przeznaczony dla legalnie posiadanej kopii Soldier of Fortune: Payback.\r\n\r\nWszelka odpowiedzialność prawna wynikająca z używania tego programu spoczywa na tobie. Program jest udostępniany w stanie, w jakim jest. Autor nie odpowiada za szkody, utratę danych ani zmiany plików gry powstałe w wyniku używania.\r\n\r\nAby używać programu, musisz zaakceptować tę umowę.",
			"Ez a program a Soldier of Fortune: Payback jogszerűen birtokolt példányához készült.\r\n\r\nA program használatából eredő jogi felelősség téged terhel. A program adott állapotában érhető el. A készítő nem vállal felelősséget a használatból eredő kárért, adatvesztésért vagy a játékfájlok módosulásáért.\r\n\r\nA program használatához el kell fogadnod ezt a szerződést.",
			"Este programa destina-se a uma cópia legalmente adquirida de Soldier of Fortune: Payback.\r\n\r\nQualquer responsabilidade legal decorrente do uso deste programa é sua. O programa é fornecido tal como está. O autor não aceita responsabilidade por danos, perda de dados ou alterações nos ficheiros do jogo resultantes do uso.\r\n\r\nTem de aceitar este acordo para usar o programa.");
		Add("idle",
			"게임을 끈 상태에서 바꾸세요. 바꾼 뒤에는 게임을 다시 실행해야 합니다.",
			"Close the game before changing these. Restart the game afterwards.",
			"Close the game before changing these. Restart the game afterwards.",
			"Schließen Sie das Spiel, bevor Sie etwas ändern. Starten Sie das Spiel danach neu.",
			"変更する前にゲームを終了してください。変更後はゲームを再起動してください。",
			"變更前請先關閉遊戲。變更後請重新啟動遊戲。",
			"更改前请先关闭游戏。更改后请重新启动游戏。",
			"Закройте игру перед изменением. После изменения запустите игру снова.",
			"Fermez le jeu avant de modifier. Relancez le jeu ensuite.",
			"Chiudi il gioco prima di modificare. Poi riavvia il gioco.",
			"Cierra el juego antes de cambiar. Después vuelve a iniciar el juego.",
			"Sluit het spel voordat u iets wijzigt. Start het spel daarna opnieuw.",
			"Stäng spelet innan du ändrar. Starta sedan om spelet.",
			"Lukk spillet før du endrer. Start spillet på nytt etterpå.",
			"Luk spillet, før du ændrer. Start spillet igen bagefter.",
			"Sulje peli ennen muutoksia. Käynnistä peli sen jälkeen uudelleen.",
			"Před změnou hru ukončete. Poté hru znovu spusťte.",
			"Pred zmenou hru ukončite. Potom hru znova spustite.",
			"Zamknij grę przed zmianą. Potem uruchom grę ponownie.",
			"Módosítás előtt zárd be a játékot. Utána indítsd újra.",
			"Feche o jogo antes de alterar. Depois inicie o jogo novamente.");
		Add("applied",
			"적용했습니다. 게임을 다시 실행하세요.",
			"Applied. Restart the game.",
			"Applied. Restart the game.",
			"Übernommen. Starten Sie das Spiel neu.",
			"適用しました。ゲームを再起動してください。",
			"已套用。請重新啟動遊戲。",
			"已应用。请重新启动游戏。",
			"Применено. Запустите игру снова.",
			"Appliqué. Relancez le jeu.",
			"Applicato. Riavvia il gioco.",
			"Aplicado. Vuelve a iniciar el juego.",
			"Toegepast. Start het spel opnieuw.",
			"Tillämpat. Starta om spelet.",
			"Brukt. Start spillet på nytt.",
			"Anvendt. Start spillet igen.",
			"Otettu käyttöön. Käynnistä peli uudelleen.",
			"Použito. Spusťte hru znovu.",
			"Použité. Spustite hru znova.",
			"Zastosowano. Uruchom grę ponownie.",
			"Alkalmazva. Indítsd újra a játékot.",
			"Aplicado. Inicie o jogo novamente.");
		Add("removed",
			"해제했습니다. 게임을 다시 실행하세요.",
			"Removed. Restart the game.",
			"Removed. Restart the game.",
			"Entfernt. Starten Sie das Spiel neu.",
			"解除しました。ゲームを再起動してください。",
			"已解除。請重新啟動遊戲。",
			"已解除。请重新启动游戏。",
			"Снято. Запустите игру снова.",
			"Retiré. Relancez le jeu.",
			"Rimosso. Riavvia il gioco.",
			"Quitado. Vuelve a iniciar el juego.",
			"Verwijderd. Start het spel opnieuw.",
			"Borttaget. Starta om spelet.",
			"Fjernet. Start spillet på nytt.",
			"Fjernet. Start spillet igen.",
			"Poistettu. Käynnistä peli uudelleen.",
			"Odebráno. Spusťte hru znovu.",
			"Odstránené. Spustite hru znova.",
			"Usunięto. Uruchom grę ponownie.",
			"Eltávolítva. Indítsd újra a játékot.",
			"Removido. Inicie o jogo novamente.");
		Add("fps-done",
			"탄이 지나가는 시간을 초당 60회로 맞춰 두었습니다.\n게임을 다시 실행하세요.",
			"Bullet travel is now 60 steps a second.\nRestart the game.",
			"Bullet travel is now 60 steps a second.\nRestart the game.",
			"Die Geschossbewegung läuft jetzt mit 60 Schritten pro Sekunde.\nStarten Sie das Spiel neu.",
			"弾の移動判定を毎秒60回に合わせました。\nゲームを再起動してください。",
			"子彈移動判定已改為每秒 60 次。\n請重新啟動遊戲。",
			"子弹移动判定已改为每秒 60 次。\n请重新启动游戏。",
			"Движение пули теперь считается 60 раз в секунду.\nЗапустите игру снова.",
			"Le déplacement des balles est maintenant de 60 pas par seconde.\nRelancez le jeu.",
			"Il movimento dei proiettili ora è di 60 passi al secondo.\nRiavvia il gioco.",
			"El movimiento de las balas ahora es de 60 pasos por segundo.\nVuelve a iniciar el juego.",
			"Kogelbeweging is nu 60 stappen per seconde.\nStart het spel opnieuw.",
			"Kulans rörelse är nu 60 steg per sekund.\nStarta om spelet.",
			"Kulebevegelsen er nå 60 steg i sekundet.\nStart spillet på nytt.",
			"Kuglens bevægelse er nu 60 trin i sekundet.\nStart spillet igen.",
			"Luodin liike on nyt 60 askelta sekunnissa.\nKäynnistä peli uudelleen.",
			"Pohyb střely je teď 60 kroků za sekundu.\nSpusťte hru znovu.",
			"Pohyb strely je teraz 60 krokov za sekundu.\nSpustite hru znova.",
			"Ruch pocisku to teraz 60 kroków na sekundę.\nUruchom grę ponownie.",
			"A lövedék mozgása most másodpercenként 60 lépés.\nIndítsd újra a játékot.",
			"O movimento da bala agora é de 60 passos por segundo.\nInicie o jogo novamente.");
		Add("mouse-title",
			"마우스 속도", "Mouse speed", "Mouse speed", "Mausgeschwindigkeit", "マウス速度", "滑鼠速度", "鼠标速度", "Скорость мыши",
			"Vitesse de la souris", "Velocità del mouse", "Velocidad del ratón", "Muissnelheid", " Mushastighet".Trim(), "Musehastighet", "Musehastighed", "Hiiren nopeus",
			"Rychlost myši", "Rýchlosť myši", "Szybkość myszy", "Egérsebesség", "Velocidade do rato");
		Add("mouse-summary",
			"옵션의 마우스 감도 0은 원래보다 10배 느리고, 10은 예전 슬라이더 5와 같습니다. 마우스 속도가 너무 빠르다고 생각하면 활성화하세요.",
			"Sensitivity 0 is ten times slower than the original. Sensitivity 10 matches the old slider 5. Enable this if the mouse feels too fast.",
			"Sensitivity 0 is ten times slower than the original. Sensitivity 10 matches the old slider 5. Enable this if the mouse feels too fast.",
			"Empfindlichkeit 0 ist zehnmal langsamer als zuvor. Empfindlichkeit 10 entspricht dem alten Regler 5. Aktivieren Sie dies, wenn die Maus zu schnell ist.",
			"感度0は以前より10倍遅く、感度10は以前のスライダー5と同じです。マウス速度が速すぎると感じたら有効にしてください。",
			"靈敏度 0 比原本慢 10 倍，靈敏度 10 等於以前的滑桿 5。若覺得滑鼠速度太快，請啟用此項。",
			"灵敏度 0 比原来慢 10 倍，灵敏度 10 等于以前的滑杆 5。若觉得鼠标速度太快，请启用此项。",
			"Чувствительность 0 в десять раз медленнее исходной. Чувствительность 10 совпадает со старым ползунком 5. Включите, если скорость мыши кажется слишком высокой.",
			"La sensibilité 0 est dix fois plus lente qu'avant. La sensibilité 10 correspond à l'ancien curseur 5. Activez ceci si la souris vous semble trop rapide.",
			"La sensibilità 0 è dieci volte più lenta di prima. La sensibilità 10 corrisponde al vecchio cursore 5. Attiva se il mouse ti sembra troppo veloce.",
			"La sensibilidad 0 es diez veces más lenta que antes. La sensibilidad 10 coincide con el antiguo control 5. Actívalo si el ratón te parece demasiado rápido.",
			"Gevoeligheid 0 is tien keer langzamer dan eerst. Gevoeligheid 10 komt overeen met de oude schuif 5. Schakel dit in als de muis te snel aanvoelt.",
			"Känslighet 0 är tio gånger långsammare än tidigare. Känslighet 10 motsvarar det gamla reglaget 5. Aktivera detta om musen känns för snabb.",
			"Følsomhet 0 er ti ganger tregere enn før. Følsomhet 10 tilsvarer den gamle glidebryteren 5. Aktiver dette hvis musen føles for rask.",
			"Følsomhed 0 er ti gange langsommere end før. Følsomhed 10 svarer til den gamle skyder 5. Aktivér dette, hvis musen føles for hurtig.",
			"Herkkyys 0 on kymmenen kertaa hitaampi kuin ennen. Herkkyys 10 vastaa vanhaa liukusäädintä 5. Ota tämä käyttöön, jos hiiri tuntuu liian nopealta.",
			"Citlivost 0 je desetkrát pomalejší než dřív. Citlivost 10 odpovídá starému posuvníku 5. Zapněte, pokud se vám myš zdá příliš rychlá.",
			"Citlivosť 0 je desaťkrát pomalšia ako predtým. Citlivosť 10 zodpovedá starému posuvníku 5. Zapnite, ak sa vám myš zdá príliš rýchla.",
			"Czułość 0 jest dziesięć razy wolniejsza niż wcześniej. Czułość 10 odpowiada dawnemu suwakowi 5. Włącz, jeśli mysz wydaje się zbyt szybka.",
			"A 0-s érzékenység tízszer lassabb a réginél. A 10-es a régi 5-ös csúszkának felel meg. Kapcsold be, ha az egér túl gyorsnak tűnik.",
			"A sensibilidade 0 é dez vezes mais lenta do que antes. A sensibilidade 10 corresponde ao antigo cursor 5. Ative isto se o rato parecer demasiado rápido.");
		Add("mouse-files",
			"바꾸는 파일: CloakNTEngine.dll\r\n처음 적용할 때 CloakNTEngine.dll.bak 백업을 만듭니다.",
			"Files changed: CloakNTEngine.dll\r\nThe first apply also creates CloakNTEngine.dll.bak.",
			"Files changed: CloakNTEngine.dll\r\nThe first time you apply it, CloakNTEngine.dll.bak is created.",
			"Geänderte Dateien: CloakNTEngine.dll\r\nBeim ersten Anwenden wird CloakNTEngine.dll.bak erstellt.",
			"変更するファイル: CloakNTEngine.dll\r\n初めて適用すると CloakNTEngine.dll.bak を作成します。",
			"變更的檔案: CloakNTEngine.dll\r\n第一次套用時會建立 CloakNTEngine.dll.bak。",
			"更改的文件: CloakNTEngine.dll\r\n第一次应用时会创建 CloakNTEngine.dll.bak。",
			"Изменяемые файлы: CloakNTEngine.dll\r\nПри первом применении создаётся CloakNTEngine.dll.bak.",
			"Fichiers modifiés : CloakNTEngine.dll\r\nLa première application crée aussi CloakNTEngine.dll.bak.",
			"File modificati: CloakNTEngine.dll\r\nLa prima applicazione crea anche CloakNTEngine.dll.bak.",
			"Archivos cambiados: CloakNTEngine.dll\r\nLa primera aplicación también crea CloakNTEngine.dll.bak.",
			"Gewijzigde bestanden: CloakNTEngine.dll\r\nBij de eerste toepassing wordt ook CloakNTEngine.dll.bak gemaakt.",
			"Ändrade filer: CloakNTEngine.dll\r\nFörsta gången skapas också CloakNTEngine.dll.bak.",
			"Endrede filer: CloakNTEngine.dll\r\nFørste gang opprettes også CloakNTEngine.dll.bak.",
			"Ændrede filer: CloakNTEngine.dll\r\nFørste gang oprettes også CloakNTEngine.dll.bak.",
			"Muutetut tiedostot: CloakNTEngine.dll\r\nEnsimmäisellä kerralla luodaan myös CloakNTEngine.dll.bak.",
			"Měněné soubory: CloakNTEngine.dll\r\nPři prvním použití se vytvoří také CloakNTEngine.dll.bak.",
			"Menené súbory: CloakNTEngine.dll\r\nPri prvom použití sa vytvorí aj CloakNTEngine.dll.bak.",
			"Zmieniane pliki: CloakNTEngine.dll\r\nPrzy pierwszym użyciu powstaje też CloakNTEngine.dll.bak.",
			"Módosított fájlok: CloakNTEngine.dll\r\nAz első alkalmazáskor létrejön a CloakNTEngine.dll.bak is.",
			"Ficheiros alterados: CloakNTEngine.dll\r\nNa primeira aplicação também é criado CloakNTEngine.dll.bak.");
		Add("violence-title",
			"폭력", "Violence", "Violence", "Gewalt", "暴力", "暴力", "暴力", "Насилие",
			"Violence", "Violenza", "Violencia", "Geweld", "Våld", "Vold", "Vold", "Väkivalta",
			"Násilí", "Násilie", "Przemoc", "Erőszak", "Violência");
		Add("violence-summary",
			"메뉴의 VIOLENCE에 맞춰 절단, 혈흔, 시체 반응이 동작합니다. 지역제한으로 폭력 기능이 비활성화 되었다면 사용하세요.",
			"Dismemberment, blood and corpse reactions follow the VIOLENCE menu. Use this if violence was disabled because of a regional restriction.",
			"Dismemberment, blood and corpse reactions follow the VIOLENCE menu. Use this if violence was disabled because of a regional restriction.",
			"Zerstückelung, Blut und Leichenreaktionen folgen dem Menü VIOLENCE. Verwenden Sie dies, wenn die Gewaltfunktionen wegen einer regionalen Beschränkung deaktiviert wurden.",
			"切断、血痕、死体の反応がメニューの VIOLENCE に従います。地域制限で暴力機能が無効になっている場合に使ってください。",
			"斷肢、血跡和屍體反應會依照選單中的 VIOLENCE。若因地區限制而停用暴力功能，請使用此項。",
			"断肢、血迹和尸体反应会依照菜单中的 VIOLENCE。若因地区限制而停用暴力功能，请使用此项。",
			"Расчленение, кровь и реакция трупов следуют пункту VIOLENCE в меню. Используйте, если насилие отключено из-за регионального ограничения.",
			"Le démembrement, le sang et les réactions des corps suivent le menu VIOLENCE. Utilisez ceci si la violence a été désactivée en raison d'une restriction régionale.",
			"Smembramento, sangue e reazioni dei cadaveri seguono il menu VIOLENCE. Usa questo se la violenza è stata disattivata per una restrizione regionale.",
			"El desmembramiento, la sangre y las reacciones de los cadáveres siguen el menú VIOLENCE. Úsalo si la violencia se desactivó por una restricción regional.",
			"Verminking, bloed en lijkreacties volgen het menu VIOLENCE. Gebruik dit als geweld is uitgeschakeld vanwege een regionale beperking.",
			"Stympning, blod och likreaktioner följer menyn VIOLENCE. Använd detta om våldet stängdes av på grund av en regional begränsning.",
			"Lemlesting, blod og likreaksjoner følger menyen VIOLENCE. Bruk dette hvis vold ble slått av på grunn av en regional begrensning.",
			"Lemlæstelse, blod og ligreaktioner følger menuen VIOLENCE. Brug dette, hvis vold blev slået fra på grund af en regional begrænsning.",
			"Silpominen, veri ja ruumiiden reaktiot seuraavat VIOLENCE-valikkoa. Käytä tätä, jos väkivalta on poistettu käytöstä alueellisen rajoituksen vuoksi.",
			"Oddělování končetin, krev a reakce mrtvol se řídí nabídkou VIOLENCE. Použijte, pokud bylo násilí vypnuto kvůli regionálnímu omezení.",
			"Oddeľovanie končatín, krv a reakcie mŕtvol sa riadia ponukou VIOLENCE. Použite, ak bolo násilie vypnuté kvôli regionálnemu obmedzeniu.",
			"Odcinanie kończyn, krew i reakcje zwłok zależą od menu VIOLENCE. Użyj, jeśli przemoc została wyłączona z powodu ograniczenia regionalnego.",
			"A csonkítás, a vér és a holttestek reakciója a VIOLENCE menüt követi. Használd, ha az erőszakot regionális korlátozás miatt kapcsolták ki.",
			"O desmembramento, o sangue e as reações dos cadáveres seguem o menu VIOLENCE. Use isto se a violência foi desativada por uma restrição regional.");
		Add("violence-files",
			"바꾸는 파일: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Files changed: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Files changed: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Geänderte Dateien: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"変更するファイル: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"變更的檔案: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"更改的文件: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Изменяемые файлы: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Fichiers modifiés : CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"File modificati: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Archivos cambiados: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Gewijzigde bestanden: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Ändrade filer: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Endrede filer: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Ændrede filer: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Muutetut tiedostot: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Měněné soubory: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Menené súbory: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Zmieniane pliki: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Módosított fájlok: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd",
			"Ficheiros alterados: CloakNTEngine.dll, Gui2\\options.xml\r\nPropsets\\body.def\r\nPropsets\\Decals\\hit_blood1.dds, ex_blood_0.dds, ex_blood_1.dds, ex_blood_2.dds\r\nPropsets\\Particles\\blood_1.dds\r\nPropsets\\Particles\\body\\blood_01.ptd, blood_02.ptd, blood_03.ptd, blood_back_01.ptd, _EMIT_blood.ptd");
		Add("fps-title",
			"고주사율 명중", "High refresh hits", "High refresh hits", "Treffer bei hoher Bildrate", "高リフレッシュ命中", "高更新率命中", "高刷新率命中", "Попадания при высокой частоте",
			"Impacts à haute fréquence", "Colpi ad alto refresh", "Impactos a alta frecuencia", "Treffers bij hoge verversing", "Träffar vid hög uppdatering", "Treff ved høy oppdatering", "Træf ved høj opdatering", "Osumat korkealla virkistystaajuudella",
			"Zásahy při vysoké obnovovací frekvenci", "Zásahy pri vysokej obnovovacej frekvencii", "Trafienia przy wysokim odświeżaniu", "Találatok magas képfrissítésen", "Acertos em alta atualização");
		Add("fps-summary",
			"탄이 날아가는 판정을 초당 60회로 맞춰, 높은 주사율에서도 총알이 적을 지나가지 않게 합니다. 높은 새로고침 빈도 모니터를 사용중이라면 활성화하세요.",
			"Bullet travel is capped at 60 steps a second, so shots still hit at a high refresh rate. Enable this if you are using a high refresh rate monitor.",
			"Bullet travel is capped at 60 steps a second, so shots still hit on a high refresh rate. Enable this if you are using a high refresh rate monitor.",
			"Die Geschossbewegung ist auf 60 Schritte pro Sekunde begrenzt, damit Treffer auch bei hoher Bildrate sitzen. Aktivieren Sie dies, wenn Sie einen Monitor mit hoher Bildwiederholfrequenz verwenden.",
			"弾の移動判定を毎秒60回に抑え、高いリフレッシュレートでも弾が敵をすり抜けないようにします。高いリフレッシュレートのモニターを使っている場合は有効にしてください。",
			"子彈移動判定限制為每秒 60 次，讓高更新率下子彈仍能打中敵人。若正在使用高更新率螢幕，請啟用此項。",
			"子弹移动判定限制为每秒 60 次，让高刷新率下子弹仍能打中敌人。若正在使用高刷新率显示器，请启用此项。",
			"Движение пули ограничено 60 шагами в секунду, чтобы выстрелы попадали и при высокой частоте. Включите, если используете монитор с высокой частотой обновления.",
			"Le déplacement des balles est limité à 60 pas par seconde, pour que les tirs touchent encore à haute fréquence. Activez ceci si vous utilisez un moniteur à fréquence de rafraîchissement élevée.",
			"Il movimento dei proiettili è limitato a 60 passi al secondo, così i colpi vanno a segno anche ad alto refresh. Attiva se stai usando un monitor ad alta frequenza di aggiornamento.",
			"El movimiento de las balas se limita a 60 pasos por segundo, para que los disparos sigan acertando a alta frecuencia. Actívalo si usas un monitor de alta frecuencia de actualización.",
			"Kogelbeweging is beperkt tot 60 stappen per seconde, zodat schoten ook bij een hoge verversing raken. Schakel dit in als u een monitor met een hoge verversingsfrequentie gebruikt.",
			"Kulans rörelse begränsas till 60 steg per sekund, så skotten träffar även vid hög uppdatering. Aktivera detta om du använder en skärm med hög uppdateringsfrekvens.",
			"Kulebevegelsen begrenses til 60 steg i sekundet, slik at skudd fortsatt treffer ved høy oppdatering. Aktiver dette hvis du bruker en skjerm med høy oppdateringsfrekvens.",
			"Kuglens bevægelse begrænses til 60 trin i sekundet, så skud stadig rammer ved høj opdatering. Aktivér dette, hvis du bruger en skærm med høj opdateringshastighed.",
			"Luodin liike rajataan 60 askeleeseen sekunnissa, jotta osumat toimivat korkeallakin virkistystaajuudella. Ota tämä käyttöön, jos käytät korkean virkistystaajuuden näyttöä.",
			"Pohyb střely je omezen na 60 kroků za sekundu, aby zásahy fungovaly i při vysoké frekvenci. Zapněte, pokud používáte monitor s vysokou obnovovací frekvencí.",
			"Pohyb strely je obmedzený na 60 krokov za sekundu, aby zásahy fungovali aj pri vysokej frekvencii. Zapnite, ak používate monitor s vysokou obnovovacou frekvenciou.",
			"Ruch pocisku jest ograniczony do 60 kroków na sekundę, aby strzały trafiały także przy wysokim odświeżaniu. Włącz, jeśli używasz monitora o wysokiej częstotliwości odświeżania.",
			"A lövedék mozgása másodpercenként 60 lépésre van korlátozva, hogy a lövések magas képfrissítésen is találjanak. Kapcsold be, ha magas képfrissítésű monitort használsz.",
			"O movimento da bala fica limitado a 60 passos por segundo, para os tiros acertarem mesmo em alta atualização. Ative isto se estiver a usar um monitor de alta taxa de atualização.");
		Add("fps-files",
			"바꾸는 파일: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Geänderte Dateien: CloakNTEngine.dll", "変更するファイル: CloakNTEngine.dll", "變更的檔案: CloakNTEngine.dll", "更改的文件: CloakNTEngine.dll", "Изменяемые файлы: CloakNTEngine.dll",
			"Fichiers modifiés : CloakNTEngine.dll", "File modificati: CloakNTEngine.dll", "Archivos cambiados: CloakNTEngine.dll", "Gewijzigde bestanden: CloakNTEngine.dll", "Ändrade filer: CloakNTEngine.dll", "Endrede filer: CloakNTEngine.dll", "Ændrede filer: CloakNTEngine.dll", "Muutetut tiedostot: CloakNTEngine.dll",
			"Měněné soubory: CloakNTEngine.dll", "Menené súbory: CloakNTEngine.dll", "Zmieniane pliki: CloakNTEngine.dll", "Módosított fájlok: CloakNTEngine.dll", "Ficheiros alterados: CloakNTEngine.dll");
		Add("corpse-title",
			"시체 분해", "Corpse break-up", "Corpse break-up", "Leichen zerstückeln", "死体の切断", "屍體分解", "尸体分解", "Разделка трупов",
			"Découpe des corps", "Smembramento dei cadaveri", "Despiece de cadáveres", "Lijken uiteen laten vallen", "Styckning av lik", "Oppdeling av lik", "Opskæring af lig", "Ruumiin silpominen",
			"Rozklad mrtvol", "Rozklad mŕtvol", "Rozczłonkowanie zwłok", "Holttestek feldarabolása", "Desmembramento de cadáveres");
		Add("corpse-summary",
			"죽은 뒤에도 맞은 팔다리가 잘리게 합니다. 시체에 다가갈 때 깜빡임이 있으면 이 항목을 끄세요. 이 기능을 켜면 시체가 깜빡일 수 있습니다.",
			"Hit limbs can still be cut after death. Turn this off if corpses flicker as you walk up to them. Turning this on can make corpses flicker.",
			"Hit limbs can still be cut after death. Turn this off if corpses flicker as you walk up to them. Turning this on can make corpses flicker.",
			"Getroffene Gliedmaßen können auch nach dem Tod abgetrennt werden. Schalten Sie dies aus, wenn Leichen beim Annähern flackern. Wenn Sie diese Funktion einschalten, können Leichen flackern.",
			"死亡後も当たった手足が切断されます。死体に近づいたときにちらつく場合は、この項目をオフにしてください。この機能をオンにすると、死体がちらつくことがあります。",
			"死亡後仍可切斷被擊中的四肢。若靠近屍體時出現閃爍，請關閉此項。開啟此功能後，屍體可能會閃爍。",
			"死亡后仍可切断被击中的四肢。若靠近尸体时出现闪烁，请关闭此项。开启此功能后，尸体可能会闪烁。",
			"Попавшие конечности можно отделить и после смерти. Отключите это, если трупы мерцают при приближении. Если включить эту функцию, трупы могут мерцать.",
			"Les membres touchés peuvent encore être coupés après la mort. Désactivez ceci si les corps clignotent à l'approche. Activer cette fonction peut faire clignoter les corps.",
			"Gli arti colpiti possono ancora essere tagliati dopo la morte. Disattiva se i cadaveri lampeggiano quando ti avvicini. Attivare questa funzione può far lampeggiare i cadaveri.",
			"Los miembros alcanzados aún pueden cortarse después de morir. Desactívalo si los cadáveres parpadean al acercarte. Activar esta función puede hacer que los cadáveres parpadeen.",
			"Getroffen ledematen kunnen na de dood nog worden afgesneden. Zet dit uit als lijken flikkeren als u dichterbij komt. Als u deze functie inschakelt, kunnen lijken flikkeren.",
			"Träffade lemmar kan fortfarande kapas efter döden. Stäng av detta om lik flimrar när du går nära. Om du slår på den här funktionen kan lik flimra.",
			"Treffede lemmer kan fortsatt kuttes etter døden. Slå dette av hvis lik flimrer når du går nær. Hvis du slår på denne funksjonen, kan lik flimre.",
			"Ramte lemmer kan stadig skæres af efter døden. Slå dette fra, hvis lig flimrer, når du går tæt på. Hvis du slår denne funktion til, kan lig flimre.",
			"Osuman saaneet raajat voidaan katkaista vielä kuoleman jälkeen. Poista tämä käytöstä, jos ruumiit välkkyvät lähestyttäessä. Tämän toiminnon käyttöönotto voi saada ruumiit välkkymään.",
			"Zasažené končetiny lze oddělit i po smrti. Vypněte to, pokud mrtvoly při přiblížení blikají. Po zapnutí této funkce mohou mrtvoly blikat.",
			"Zasiahnuté končatiny možno oddeliť aj po smrti. Vypnite to, ak mŕtvoly pri priblížení blikajú. Po zapnutí tejto funkcie môžu mŕtvoly blikať.",
			"Trafione kończyny można odciąć także po śmierci. Wyłącz to, jeśli zwłoki migają przy podejściu. Włączenie tej funkcji może sprawić, że zwłoki będą migać.",
			"A talált végtagok a halál után is levághatók. Kapcsold ki, ha a holttestek villognak, amikor közel mész. Ha bekapcsolod ezt a funkciót, a holttestek villoghatnak.",
			"Os membros atingidos ainda podem ser cortados depois da morte. Desligue isto se os cadáveres piscarem ao aproximar-se. Ligar esta função pode fazer os cadáveres piscar.");
		Add("corpse-files",
			"바꾸는 파일: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Geänderte Dateien: CloakNTEngine.dll", "変更するファイル: CloakNTEngine.dll", "變更的檔案: CloakNTEngine.dll", "更改的文件: CloakNTEngine.dll", "Изменяемые файлы: CloakNTEngine.dll",
			"Fichiers modifiés : CloakNTEngine.dll", "File modificati: CloakNTEngine.dll", "Archivos cambiados: CloakNTEngine.dll", "Gewijzigde bestanden: CloakNTEngine.dll", "Ändrade filer: CloakNTEngine.dll", "Endrede filer: CloakNTEngine.dll", "Ændrede filer: CloakNTEngine.dll", "Muutetut tiedostot: CloakNTEngine.dll",
			"Měněné soubory: CloakNTEngine.dll", "Menené súbory: CloakNTEngine.dll", "Zmieniane pliki: CloakNTEngine.dll", "Módosított fájlok: CloakNTEngine.dll", "Ficheiros alterados: CloakNTEngine.dll");
		Add("res-title",
			"해상도 유지", "Keep resolution", "Keep resolution", "Auflösung behalten", "解像度の維持", "保持解析度", "保持分辨率", "Сохранять разрешение",
			"Conserver la résolution", "Mantieni la risoluzione", "Mantener la resolución", "Resolutie behouden", "Behåll upplösning", "Behold oppløsning", "Behold opløsning", "Säilytä resoluutio",
			"Zachovat rozlišení", "Zachovať rozlíšenie", "Zachowaj rozdzielczość", "Felbontás megtartása", "Manter a resolução");
		Add("res-summary",
			"게임 내 옵션기능 버그로 해상도가 원래대로 돌아가는걸 방지합니다.",
			"Prevents the resolution from returning to the previous value because of a bug in the in-game options.",
			"Prevents the resolution from returning to the previous value because of a bug in the in-game options.",
			"Verhindert, dass die Auflösung wegen eines Fehlers in den Spieloptionen wieder auf den vorherigen Wert zurückgesetzt wird.",
			"ゲーム内オプション機能の不具合で解像度が元に戻るのを防ぎます。",
			"防止因遊戲內選項功能的錯誤而使解析度回到原本的設定。",
			"防止因游戏内选项功能的错误而使分辨率回到原本的设置。",
			"Не даёт разрешению вернуться к прежнему значению из-за ошибки параметров в игре.",
			"Empêche la résolution de revenir à sa valeur précédente à cause d'un bug des options du jeu.",
			"Impedisce che la risoluzione torni al valore precedente a causa di un bug delle opzioni di gioco.",
			"Evita que la resolución vuelva al valor anterior por un error de las opciones del juego.",
			"Voorkomt dat de resolutie terugkeert naar de vorige waarde door een fout in de opties van het spel.",
			"Förhindrar att upplösningen återgår till det tidigare värdet på grund av ett fel i spelets alternativ.",
			"Hindrer at oppløsningen går tilbake til den forrige verdien på grunn av en feil i spillets valg.",
			"Forhindrer, at opløsningen vender tilbage til den tidligere værdi på grund af en fejl i spillets indstillinger.",
			"Estää resoluutiota palaamasta aiempaan arvoon pelin asetusvirheen vuoksi.",
			"Zabrání tomu, aby se rozlišení kvůli chybě voleb ve hře vrátilo na původní hodnotu.",
			"Zabráni tomu, aby sa rozlíšenie pre chybu volieb v hre vrátilo na pôvodnú hodnotu.",
			"Zapobiega powrotowi rozdzielczości do poprzedniej wartości z powodu błędu opcji w grze.",
			"Megakadályozza, hogy a felbontás a játék beállításainak hibája miatt visszaálljon a korábbi értékre.",
			"Impede que a resolução volte ao valor anterior por causa de um erro nas opções do jogo.");
		Add("res-files",
			"바꾸는 파일: Gui2\\options.xml, Gui2\\graphics.xml",
			"Files changed: Gui2\\options.xml, Gui2\\graphics.xml",
			"Files changed: Gui2\\options.xml, Gui2\\graphics.xml",
			"Geänderte Dateien: Gui2\\options.xml, Gui2\\graphics.xml",
			"変更するファイル: Gui2\\options.xml, Gui2\\graphics.xml",
			"變更的檔案: Gui2\\options.xml, Gui2\\graphics.xml",
			"更改的文件: Gui2\\options.xml, Gui2\\graphics.xml",
			"Изменяемые файлы: Gui2\\options.xml, Gui2\\graphics.xml",
			"Fichiers modifiés : Gui2\\options.xml, Gui2\\graphics.xml",
			"File modificati: Gui2\\options.xml, Gui2\\graphics.xml",
			"Archivos cambiados: Gui2\\options.xml, Gui2\\graphics.xml",
			"Gewijzigde bestanden: Gui2\\options.xml, Gui2\\graphics.xml",
			"Ändrade filer: Gui2\\options.xml, Gui2\\graphics.xml",
			"Endrede filer: Gui2\\options.xml, Gui2\\graphics.xml",
			"Ændrede filer: Gui2\\options.xml, Gui2\\graphics.xml",
			"Muutetut tiedostot: Gui2\\options.xml, Gui2\\graphics.xml",
			"Měněné soubory: Gui2\\options.xml, Gui2\\graphics.xml",
			"Menené súbory: Gui2\\options.xml, Gui2\\graphics.xml",
			"Zmieniane pliki: Gui2\\options.xml, Gui2\\graphics.xml",
			"Módosított fájlok: Gui2\\options.xml, Gui2\\graphics.xml",
			"Ficheiros alterados: Gui2\\options.xml, Gui2\\graphics.xml");
		Add("grace-title",
			"로딩 보호", "Loading protection", "Loading protection", "Ladeschutz", "ロード保護", "載入保護", "载入保护", "Защита после загрузки",
			"Protection au chargement", "Protezione al caricamento", "Protección al cargar", "Laadbescherming", "Laddningsskydd", "Lastbeskyttelse", "Indlæsningsbeskyttelse", "Lataussuoja",
			"Ochrana po načtení", "Ochrana po načítaní", "Ochrona po wczytaniu", "Betöltési védelem", "Proteção ao carregar");
		Add("grace-summary",
			"체크포인트를 불러온 뒤 5초 동안 플레이어가 피해를 받지 않습니다. 보호 중에는 화면 가장자리에 옅은 흰색 타원형 비네팅이 나타납니다.",
			"For 5 seconds after a load, only the player takes no damage, and a faint white border stays on the screen. Prevents dying as soon as a checkpoint starts because of a level design flaw in the game.",
			"For 5 seconds after a load, only the player takes no damage, and a faint white border stays on the screen. Prevents dying as soon as a checkpoint starts because of a level design flaw in the game.",
			"Fünf Sekunden nach dem Laden erleidet nur der Spieler keinen Schaden, und ein schwacher weißer Rand bleibt sichtbar. Verhindert, dass man wegen eines Fehlers im Leveldesign sofort nach dem Start eines Kontrollpunkts stirbt.",
			"読み込み後の5秒間、プレイヤーだけがダメージを受けず、画面の縁に薄い白い表示が出ます。ゲームのレベルデザインの欠陥で、チェックポイント開始直後に死ぬ状況を防ぎます。",
			"載入後 5 秒內只有玩家不受傷害，期間畫面邊緣會出現淡淡的白邊。防止因遊戲關卡設計缺陷而在檢查點開始後立刻死亡。",
			"载入后 5 秒内只有玩家不受伤害，期间画面边缘会出现淡淡的白边。防止因游戏关卡设计缺陷而在检查点开始后立刻死亡。",
			"В течение 5 секунд после загрузки урон не получает только игрок, и по краю экрана видна слабая белая рамка. Не даёт погибнуть сразу после начала контрольной точки из-за ошибки дизайна уровня.",
			"Pendant 5 secondes après un chargement, seul le joueur ne subit aucun dégât, et un léger bord blanc reste visible. Empêche de mourir dès le début d'un point de contrôle à cause d'un défaut de conception des niveaux.",
			"Per 5 secondi dopo un caricamento solo il giocatore non subisce danni, e resta un leggero bordo bianco. Impedisce di morire appena inizia un checkpoint a causa di un difetto di progettazione dei livelli.",
			"Durante 5 segundos tras una carga, solo el jugador no recibe daño y se ve un borde blanco tenue. Evita morir nada más empezar un punto de control por un fallo de diseño de niveles.",
			"Gedurende 5 seconden na het laden krijgt alleen de speler geen schade, en blijft een zwakke witte rand zichtbaar. Voorkomt dat u meteen sterft bij de start van een checkpoint door een fout in het levelontwerp.",
			"I 5 sekunder efter en laddning tar bara spelaren ingen skada, och en svag vit kant syns. Förhindrar att man dör direkt när en kontrollpunkt startar på grund av ett fel i banornas design.",
			"I 5 sekunder etter lasting tar bare spilleren ingen skade, og en svak hvit kant vises. Hindrer at man dør med en gang et sjekkpunkt starter på grunn av en feil i banedesignet.",
			"I 5 sekunder efter indlæsning tager kun spilleren ingen skade, og en svag hvid kant vises. Forhindrer, at man dør med det samme et checkpoint starter på grund af en fejl i banedesignet.",
			"Latauksen jälkeen 5 sekunnin ajan vain pelaaja ei ota vahinkoa, ja näytön reunassa näkyy heikko valkoinen reuna. Estää kuolemisen heti tarkistuspisteen alussa pelin kenttäsuunnittelun virheen vuoksi.",
			"Po dobu 5 sekund po načtení neutrpí poškození jen hráč a na okraji obrazovky je slabý bílý rámeček. Zabrání smrti hned po startu kontrolního bodu kvůli chybě v návrhu úrovně.",
			"Počas 5 sekúnd po načítaní neutrpí poškodenie len hráč a na okraji obrazovky je slabý biely rámček. Zabráni smrti hneď po štarte kontrolného bodu pre chybu v návrhu úrovne.",
			"Przez 5 sekund po wczytaniu obrażeń nie otrzymuje tylko gracz, a na krawędzi ekranu widać słabą białą ramkę. Zapobiega śmierci zaraz po starcie punktu kontrolnego z powodu błędu w projekcie poziomu.",
			"Betöltés után 5 másodpercig csak a játékos nem sebződik, és a képernyő szélén halvány fehér keret látszik. Megakadályozza, hogy a pályatervezés hibája miatt azonnal meghalj, amint egy ellenőrzőpont elindul.",
			"Durante 5 segundos após o carregamento, só o jogador não sofre dano e surge uma margem branca ténue. Impede morrer logo ao começar um ponto de controlo por causa de um defeito no desenho dos níveis.");
		Add("grace-files",
			"바꾸는 파일: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Geänderte Dateien: CloakNTEngine.dll", "変更するファイル: CloakNTEngine.dll", "變更的檔案: CloakNTEngine.dll", "更改的文件: CloakNTEngine.dll", "Изменяемые файлы: CloakNTEngine.dll",
			"Fichiers modifiés : CloakNTEngine.dll", "File modificati: CloakNTEngine.dll", "Archivos cambiados: CloakNTEngine.dll", "Gewijzigde bestanden: CloakNTEngine.dll", "Ändrade filer: CloakNTEngine.dll", "Endrede filer: CloakNTEngine.dll", "Ændrede filer: CloakNTEngine.dll", "Muutetut tiedostot: CloakNTEngine.dll",
			"Měněné soubory: CloakNTEngine.dll", "Menené súbory: CloakNTEngine.dll", "Zmieniane pliki: CloakNTEngine.dll", 			"Módosított fájlok: CloakNTEngine.dll", 			"Ficheiros alterados: CloakNTEngine.dll");
		Add("dg-title",
			"그래픽 드로워", "Graphics drawer", "Graphics drawer", "Grafikzeichner", "グラフィック描画", "圖形繪製", "图形绘制", "Графический вывод",
			"Rendu graphique", "Disegno grafico", "Dibujo gráfico", "Grafische weergave", "Grafikritning", "Grafikktegning", "Grafiktegning", "Grafiikan piirto",
			"Vykreslování grafiky", "Vykresľovanie grafiky", "Rysowanie grafiki", "Grafikai rajzolás", "Desenho gráfico");
		Add("dg-summary",
			"게임의 DirectX 9 그리기를 dgVoodoo2가 DirectX 11로 바꿉니다. 안티앨리어싱과 텍스처 필터링은 게임의 그래픽 메뉴에서 고릅니다. 이 기능은 실험적인 기능입니다.",
			"dgVoodoo2 draws the game's DirectX 9 output through DirectX 11. Choose antialiasing and texture filtering in the game's graphics menu. This feature is experimental.",
			"dgVoodoo2 draws the game's DirectX 9 output through DirectX 11. Choose antialiasing and texture filtering in the game's graphics menu. This feature is experimental.",
			"dgVoodoo2 zeichnet die DirectX-9-Ausgabe des Spiels über DirectX 11. Kantenglättung und Texturfilterung wählen Sie im Grafikmenü des Spiels. Diese Funktion ist experimentell.",
			"dgVoodoo2がゲームのDirectX 9描画をDirectX 11で行います。アンチエイリアスとテクスチャフィルタはゲームのグラフィックメニューで選びます。この機能は実験的な機能です。",
			"dgVoodoo2 把遊戲的 DirectX 9 繪製改由 DirectX 11 進行。反鋸齒和材質過濾在遊戲的圖形選單選擇。此功能為實驗性功能。",
			"dgVoodoo2 把游戏的 DirectX 9 绘制改由 DirectX 11 进行。抗锯齿和材质过滤在游戏的图形菜单选择。此功能为实验性功能。",
			"dgVoodoo2 рисует вывод DirectX 9 этой игры через DirectX 11. Сглаживание и фильтрацию текстур выбирайте в графическом меню игры. Эта функция экспериментальная.",
			"dgVoodoo2 dessine la sortie DirectX 9 du jeu via DirectX 11. Choisissez l'anticrénelage et le filtrage de texture dans le menu graphique du jeu. Cette fonction est expérimentale.",
			"dgVoodoo2 disegna l'uscita DirectX 9 del gioco tramite DirectX 11. Scegli antialiasing e filtro texture nel menu grafico del gioco. Questa funzione è sperimentale.",
			"dgVoodoo2 dibuja la salida DirectX 9 del juego mediante DirectX 11. Elige el antialiasing y el filtrado de texturas en el menú gráfico del juego. Esta función es experimental.",
			"dgVoodoo2 tekent de DirectX 9-uitvoer van het spel via DirectX 11. Kies antialiasing en textuurfiltering in het grafische menu van het spel. Deze functie is experimenteel.",
			"dgVoodoo2 ritar spelets DirectX 9-utdata via DirectX 11. Välj kantutjämning och texturfiltrering i spelets grafikmeny. Den här funktionen är experimentell.",
			"dgVoodoo2 tegner spillets DirectX 9-utdata via DirectX 11. Velg kantutjevning og teksturfiltrering i spillets grafikkmeny. Denne funksjonen er eksperimentell.",
			"dgVoodoo2 tegner spillets DirectX 9-output via DirectX 11. Vælg kantudjævning og teksturfiltrering i spillets grafikmenu. Denne funktion er eksperimentel.",
			"dgVoodoo2 piirtää pelin DirectX 9 -kuvan DirectX 11:n kautta. Valitse reunanpehmennys ja tekstuurisuodatus pelin grafiikkavalikosta. Tämä ominaisuus on kokeellinen.",
			"dgVoodoo2 vykreslí výstup DirectX 9 hry přes DirectX 11. Vyhlazování a filtrování textur zvolte v grafickém menu hry. Tato funkce je experimentální.",
			"dgVoodoo2 vykreslí výstup DirectX 9 hry cez DirectX 11. Vyhladzovanie a filtrovanie textúr zvoľte v grafickom menu hry. Táto funkcia je experimentálna.",
			"dgVoodoo2 rysuje wyjście DirectX 9 gry przez DirectX 11. Antyaliasing i filtrowanie tekstur wybierz w menu graficznym gry. Ta funkcja jest eksperymentalna.",
			"dgVoodoo2 a játék DirectX 9 kimenetét DirectX 11-en keresztül rajzolja. Az élsimítást és a textúraszűrést a játék grafikai menüjében válassza ki. Ez a funkció kísérleti.",
			"dgVoodoo2 desenha a saída DirectX 9 do jogo através de DirectX 11. Escolha o antialiasing e a filtragem de texturas no menu gráfico do jogo. Esta função é experimental.");
		Add("dg-files",
			"바꾸는 파일: d3d9.dll, dgVoodoo.conf", "Files changed: d3d9.dll, dgVoodoo.conf", "Files changed: d3d9.dll, dgVoodoo.conf", "Geänderte Dateien: d3d9.dll, dgVoodoo.conf", "変更するファイル: d3d9.dll, dgVoodoo.conf", "變更的檔案: d3d9.dll, dgVoodoo.conf", "更改的文件: d3d9.dll, dgVoodoo.conf", "Изменяемые файлы: d3d9.dll, dgVoodoo.conf",
			"Fichiers modifiés : d3d9.dll, dgVoodoo.conf", "File modificati: d3d9.dll, dgVoodoo.conf", "Archivos cambiados: d3d9.dll, dgVoodoo.conf", "Gewijzigde bestanden: d3d9.dll, dgVoodoo.conf", "Ändrade filer: d3d9.dll, dgVoodoo.conf", "Endrede filer: d3d9.dll, dgVoodoo.conf", "Ændrede filer: d3d9.dll, dgVoodoo.conf", "Muutetut tiedostot: d3d9.dll, dgVoodoo.conf",
			"Měněné soubory: d3d9.dll, dgVoodoo.conf", "Menené súbory: d3d9.dll, dgVoodoo.conf", "Zmieniane pliki: d3d9.dll, dgVoodoo.conf", "Módosított fájlok: d3d9.dll, dgVoodoo.conf", "Ficheiros alterados: d3d9.dll, dgVoodoo.conf");
		Add("fn-title",
			"노트북 Fn 키", "Laptop Fn keys", "Laptop Fn keys", "Laptop-Fn-Tasten", "ノートPCのFnキー", "筆記型電腦 Fn 鍵", "笔记本电脑 Fn 键", "Клавиши Fn ноутбука",
			"Touches Fn du portable", "Tasti Fn del portatile", "Teclas Fn del portátil", "Fn-toetsen van de laptop", "Fn-tangenter på datorn", "Fn-taster på den bærbare", "Fn-taster på computeren", "Kannettavan Fn-näppäimet",
			"Klávesy Fn notebooku", "Klávesy Fn notebooku", "Klawisze Fn laptopa", "Laptop Fn billentyűk", "Teclas Fn do portátil");
		Add("fn-summary",
			"게임이 키보드를 독점하지 않게 합니다. 게임이 켜져 있어도 Fn과 F 키로 밝기와 볼륨을 조절할 수 있습니다. 노트북 사용시 활성화하세요.",
			"Stops the game from taking exclusive control of the keyboard. Brightness and volume Fn+F keys keep working while the game is open. Enable this when using a laptop.",
			"Stops the game from taking exclusive control of the keyboard. Brightness and volume Fn+F keys keep working while the game is open. Enable this when using a laptop.",
			"Verhindert, dass das Spiel die Tastatur exklusiv übernimmt. Helligkeit und Lautstärke mit Fn+F bleiben bei laufendem Spiel nutzbar. Aktivieren Sie dies bei Verwendung eines Laptops.",
			"ゲームがキーボードを独占しないようにします。ゲーム中でもFnとFキーで明るさと音量を変えられます。ノートPCを使う場合は有効にしてください。",
			"讓遊戲不再獨佔鍵盤。遊戲開啟時仍可用 Fn 加 F 鍵調整亮度和音量。使用筆記型電腦時請啟用。",
			"让游戏不再独占键盘。游戏开启时仍可用 Fn 加 F 键调整亮度和音量。使用笔记本电脑时请启用。",
			"Игра больше не забирает клавиатуру целиком. Пока игра открыта, Fn и F по-прежнему меняют яркость и громкость. Включите при использовании ноутбука.",
			"Empêche le jeu de prendre le clavier en exclusivité. Les touches Fn+F de luminosité et de volume restent utilisables pendant la partie. Activez ceci si vous utilisez un portable.",
			"Impedisce al gioco di prendere il controllo esclusivo della tastiera. I tasti Fn+F di luminosità e volume restano utilizzabili a gioco aperto. Attiva se usi un portatile.",
			"Impide que el juego tome el control exclusivo del teclado. Las teclas Fn+F de brillo y volumen siguen funcionando con el juego abierto. Actívalo si usas un portátil.",
			"Voorkomt dat het spel het toetsenbord exclusief overneemt. Helderheid en volume met Fn+F blijven werken terwijl het spel open is. Schakel dit in bij gebruik van een laptop.",
			"Hindrar spelet från att ta exklusiv kontroll över tangentbordet. Ljusstyrka och volym med Fn+F fungerar medan spelet är öppet. Aktivera detta när du använder en bärbar dator.",
			"Hindrer spillet i å ta eksklusiv kontroll over tastaturet. Lysstyrke og volum med Fn+F virker mens spillet er åpent. Aktiver dette når du bruker en bærbar PC.",
			"Forhindrer spillet i at tage eksklusiv kontrol over tastaturet. Lysstyrke og lydstyrke med Fn+F virker, mens spillet er åbent. Aktivér dette, når du bruger en bærbar computer.",
			"Estää peliä ottamasta näppäimistöä yksinomaiseen hallintaansa. Kirkkaus ja äänenvoimakkuus Fn+F-näppäimillä toimivat pelin ollessa auki. Ota tämä käyttöön kannettavaa käytettäessä.",
			"Zabrání hře převzít klávesnici výhradně pro sebe. Jas a hlasitost přes Fn+F fungují i při spuštěné hře. Zapněte při používání notebooku.",
			"Zabráni hre prevziať klávesnicu výhradne pre seba. Jas a hlasitosť cez Fn+F fungujú aj pri spustenej hre. Zapnite pri používaní notebooku.",
			"Uniemożliwia grze wyłączne przejęcie klawiatury. Jasność i głośność przez Fn+F działają przy uruchomionej grze. Włącz przy korzystaniu z laptopa.",
			"Megakadályozza, hogy a játék kizárólagosan átvegye a billentyűzetet. A fényerő és a hangerő Fn+F billentyűi a játék közben is működnek. Laptop használatakor kapcsold be.",
			"Impede que o jogo fique com o controlo exclusivo do teclado. As teclas Fn+F de brilho e volume continuam a funcionar com o jogo aberto. Ative isto ao usar um portátil.");
		Add("fn-files",
			"바꾸는 파일: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Geänderte Dateien: CloakNTEngine.dll", "変更するファイル: CloakNTEngine.dll", "變更的檔案: CloakNTEngine.dll", "更改的文件: CloakNTEngine.dll", "Изменяемые файлы: CloakNTEngine.dll",
			"Fichiers modifiés : CloakNTEngine.dll", "File modificati: CloakNTEngine.dll", "Archivos cambiados: CloakNTEngine.dll", "Gewijzigde bestanden: CloakNTEngine.dll", "Ändrade filer: CloakNTEngine.dll", "Endrede filer: CloakNTEngine.dll", "Ændrede filer: CloakNTEngine.dll", "Muutetut tiedostot: CloakNTEngine.dll",
			"Měněné soubory: CloakNTEngine.dll", "Menené súbory: CloakNTEngine.dll", "Zmieniane pliki: CloakNTEngine.dll", "Módosított fájlok: CloakNTEngine.dll", "Ficheiros alterados: CloakNTEngine.dll");
		Add("p11-title",
			"1.1 패치", "1.1 patch", "1.1 patch", "1.1-Patch", "1.1パッチ", "1.1 修補", "1.1 补丁", "Патч 1.1",
			"Patch 1.1", "Patch 1.1", "Parche 1.1", "1.1-patch", "Patch 1.1", "Patch 1.1", "Patch 1.1", "1.1-päivitys",
			"Patch 1.1", "Patch 1.1", "Patch 1.1", "1.1 javítás", "Patch 1.1");
		Add("p11-summary",
			"설치본이 이미 1.1인지 먼저 확인합니다. 이미 1.1이면 다른 기능을 바로 쓸 수 있습니다. 1.1이 아니면 공식 1.1 자료를 넣고, 적용한 뒤에는 되돌릴 수 없습니다.",
			"Checks whether this install is already 1.1. If it is, the other options are available immediately. If it is not, this adds the official 1.1 data, and that cannot be undone.",
			"Checks whether this install is already 1.1. If it is, the other options are available immediately. If it is not, this adds the official 1.1 data, and that cannot be undone.",
			"Prüft zuerst, ob diese Installation schon 1.1 ist. Wenn ja, sind die anderen Optionen sofort verfügbar. Wenn nicht, werden die offiziellen 1.1-Daten eingefügt, und das lässt sich nicht rückgängig machen.",
			"このインストールがすでに1.1かを先に確認します。すでに1.1なら、他の機能をすぐに使えます。1.1でなければ公式1.1データを入れ、適用後は元に戻せません。",
			"會先確認這個安裝是否已經是 1.1。若已是 1.1，其他功能可立即使用。若還不是，會加入官方 1.1 資料，套用後無法復原。",
			"会先确认这个安装是否已经是 1.1。若已是 1.1，其他功能可立即使用。若还不是，会加入官方 1.1 数据，应用后无法撤销。",
			"Сначала проверяет, установлена ли уже версия 1.1. Если да, остальные функции доступны сразу. Если нет, добавляются данные официального патча 1.1, и отменить это нельзя.",
			"Vérifie d'abord si cette installation est déjà en 1.1. Si oui, les autres options sont disponibles tout de suite. Sinon, les données officielles 1.1 sont ajoutées, et cette action est irréversible.",
			"Controlla prima se questa installazione è già 1.1. Se lo è, le altre opzioni sono subito disponibili. Altrimenti aggiunge i dati ufficiali 1.1, e l'operazione non si può annullare.",
			"Comprueba primero si esta instalación ya es 1.1. Si lo es, las demás opciones quedan disponibles al momento. Si no, añade los datos oficiales 1.1 y eso no se puede deshacer.",
			"Controleert eerst of deze installatie al 1.1 is. Zo ja, dan zijn de andere opties meteen beschikbaar. Zo niet, dan worden de officiële 1.1-gegevens toegevoegd, en dat kan niet ongedaan worden gemaakt.",
			"Kontrollerar först om installationen redan är 1.1. Om den är det kan de andra funktionerna användas direkt. Annars läggs den officiella 1.1-datan till, och det går inte att ångra.",
			"Sjekker først om installasjonen allerede er 1.1. Hvis den er det, kan de andre funksjonene brukes med en gang. Hvis ikke, legges de offisielle 1.1-dataene inn, og dette kan ikke angres.",
			"Tjekker først, om installationen allerede er 1.1. Hvis den er, kan de andre funktioner bruges med det samme. Hvis ikke, tilføjes de officielle 1.1-data, og det kan ikke fortrydes.",
			"Tarkistaa ensin, onko asennus jo 1.1. Jos on, muut toiminnot ovat heti käytettävissä. Jos ei, viralliset 1.1-tiedot lisätään, eikä tätä voi perua.",
			"Nejdřív zkontroluje, zda je instalace už 1.1. Pokud ano, ostatní funkce jsou hned dostupné. Pokud ne, přidají se oficiální data 1.1 a nelze to vrátit.",
			"Najprv skontroluje, či je inštalácia už 1.1. Ak áno, ostatné funkcie sú hneď dostupné. Ak nie, pridajú sa oficiálne údaje 1.1 a nedá sa to vrátiť.",
			"Najpierw sprawdza, czy instalacja jest już 1.1. Jeśli tak, pozostałe funkcje są od razu dostępne. Jeśli nie, dodawane są oficjalne dane 1.1 i tej zmiany nie można cofnąć.",
			"Először ellenőrzi, hogy a telepítés már 1.1-e. Ha igen, a többi funkció azonnal használható. Ha nem, hozzáadja a hivatalos 1.1-es adatokat, és ez nem vonható vissza.",
			"Verifica primeiro se esta instalação já é 1.1. Se for, as outras funções ficam disponíveis de imediato. Se não for, adiciona os dados oficiais 1.1, e isso não pode ser anulado.");
		Add("p11-files",
			"확인하는 파일: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. 1.1이 없을 때만 Data\\patch01_01.fs 를 넣습니다.",
			"Files checked: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs is added only when 1.1 is missing.",
			"Files checked: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs is added only when 1.1 is missing.",
			"Geprüfte Dateien: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs wird nur eingefügt, wenn 1.1 fehlt.",
			"確認するファイル: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs。1.1がないときだけ Data\\patch01_01.fs を入れます。",
			"檢查的檔案: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs。只有在沒有 1.1 時才加入 Data\\patch01_01.fs。",
			"检查的文件: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs。只有在没有 1.1 时才加入 Data\\patch01_01.fs。",
			"Проверяемые файлы: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs добавляется только если 1.1 нет.",
			"Fichiers vérifiés : sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs n'est ajouté que si la 1.1 manque.",
			"File controllati: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs viene aggiunto solo se manca la 1.1.",
			"Archivos comprobados: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs se añade solo si falta la 1.1.",
			"Gecontroleerde bestanden: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs wordt alleen toegevoegd als 1.1 ontbreekt.",
			"Filer som kontrolleras: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs läggs bara till om 1.1 saknas.",
			"Filer som sjekkes: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs legges bare inn hvis 1.1 mangler.",
			"Filer der tjekkes: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs tilføjes kun, hvis 1.1 mangler.",
			"Tarkistettavat tiedostot: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs lisätään vain, jos 1.1 puuttuu.",
			"Kontrolované soubory: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs se přidá jen tehdy, když 1.1 chybí.",
			"Kontrolované súbory: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs sa pridá len vtedy, keď 1.1 chýba.",
			"Sprawdzane pliki: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs jest dodawany tylko wtedy, gdy brakuje 1.1.",
			"Ellenőrzött fájlok: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. A Data\\patch01_01.fs csak akkor kerül be, ha az 1.1 hiányzik.",
			"Ficheiros verificados: sof3.exe, CloakNTEngine.dll, Data\\patch01_01.fs. Data\\patch01_01.fs só é adicionado quando falta a 1.1.");
		Add("weap-title",
			"숫자 무기 선택", "Number weapon select", "Number weapon select", "Waffenwahl mit Ziffern", "数字キーの武器選択", "數字鍵選武器", "数字键选武器", "Выбор оружия цифрами",
			"Choix d'arme par chiffres", "Scelta arma con i numeri", "Selección de arma con números", "Wapenkeuze met cijfers", "Vapenväl med siffror", "Våpenvalg med tall", "Våbenvalg med tal", "Aseen valinta numeroilla",
			"Výběr zbraně čísly", "Výber zbrane číslami", "Wybór broni cyframi", "Fegyverválasztás számokkal", "Escolha de arma com números");
		Add("weap-summary",
			"1은 주무기, 2는 보조무기, 3은 권총을 고릅니다. 마우스 휠로 무기를 바꾸는 기능은 그대로 둡니다.",
			"1 selects the primary weapon, 2 the secondary weapon, and 3 the pistol. Mouse-wheel weapon switching stays as it is.",
			"1 selects the primary weapon, 2 the secondary weapon, and 3 the pistol. Mouse-wheel weapon switching stays as it is.",
			"1 wählt die Primärwaffe, 2 die Sekundärwaffe und 3 die Pistole. Der Waffenwechsel mit dem Mausrad bleibt erhalten.",
			"1はメイン武器、2はサブ武器、3は拳銃を選びます。マウスホイールでの武器切り替えはそのままです。",
			"1 選主武器，2 選副武器，3 選手槍。滑鼠滾輪切換武器維持不變。",
			"1 选主武器，2 选副武器，3 选手枪。鼠标滚轮切换武器保持不变。",
			"1 выбирает основное оружие, 2 дополнительное, 3 пистолет. Смена оружия колёсиком мыши сохраняется.",
			"1 choisit l'arme principale, 2 l'arme secondaire et 3 le pistolet. Le changement d'arme à la molette reste en place.",
			"1 sceglie l'arma primaria, 2 l'arma secondaria e 3 la pistola. Il cambio arma con la rotellina resta invariato.",
			"1 elige el arma principal, 2 el arma secundaria y 3 la pistola. El cambio de arma con la rueda se mantiene.",
			"1 kiest het primaire wapen, 2 het secundaire wapen en 3 het pistool. Wisselen met het muiswiel blijft werken.",
			"1 väljer primärvapnet, 2 sekundärvapnet och 3 pistolen. Vapenbyte med mushjulet finns kvar.",
			"1 velger primærvåpenet, 2 sekundærvåpenet og 3 pistolen. Våpenbytte med musehjulet blir værende.",
			"1 vælger primærvåbnet, 2 sekundærvåbnet og 3 pistolen. Våbenskift med musehjulet bliver ved.",
			"1 valitsee pääaseen, 2 sivuaseen ja 3 pistoolin. Aseen vaihto hiiren rullalla säilyy.",
			"1 vybere hlavní zbraň, 2 vedlejší zbraň a 3 pistoli. Přepínání zbraní kolečkem myši zůstává.",
			"1 vyberie hlavnú zbraň, 2 vedľajšiu zbraň a 3 pištoľ. Prepínanie zbraní kolieskom myši zostáva.",
			"1 wybiera broń główną, 2 broń dodatkową i 3 pistolet. Zmiana broni kółkiem myszy zostaje.",
			"Az 1 az elsődleges fegyvert, a 2 a másodlagosat, a 3 a pisztolyt választja. Az egérgörgős fegyverváltás megmarad.",
			"1 escolhe a arma principal, 2 a arma secundária e 3 a pistola. A troca de arma com a roda do rato mantém-se.");
		Add("weap-files",
			"바꾸는 파일: Config\\key_binding.txt", "Files changed: Config\\key_binding.txt", "Files changed: Config\\key_binding.txt", "Geänderte Dateien: Config\\key_binding.txt", "変更するファイル: Config\\key_binding.txt", "變更的檔案: Config\\key_binding.txt", "更改的文件: Config\\key_binding.txt", "Изменяемые файлы: Config\\key_binding.txt",
			"Fichiers modifiés : Config\\key_binding.txt", "File modificati: Config\\key_binding.txt", "Archivos cambiados: Config\\key_binding.txt", "Gewijzigde bestanden: Config\\key_binding.txt", "Ändrade filer: Config\\key_binding.txt", "Endrede filer: Config\\key_binding.txt", "Ændrede filer: Config\\key_binding.txt", "Muutetut tiedostot: Config\\key_binding.txt",
			"Měněné soubory: Config\\key_binding.txt", "Menené súbory: Config\\key_binding.txt", "Zmieniane pliki: Config\\key_binding.txt", "Módosított fájlok: Config\\key_binding.txt", "Ficheiros alterados: Config\\key_binding.txt");
		Add("view-title",
			"가시거리", "View distance", "View distance", "Sichtweite", "描画距離", "可視距離", "可视距离", "Дальность видимости",
			"Distance de vue", "Distanza di visuale", "Distancia de visión", "Zichtafstand", "Siktavstånd", "Siktavstand", "Sigtbarhed", "Näkyvyysetäisyys",
			"Viditelná vzdálenost", "Viditeľná vzdialenosť", "Zasięg widzenia", "Látótávolság", "Distância de visão");
		Add("view-summary",
			"물체, 풀, 안개 거리를 각각 30씩 늘려 더 멀리 있는 오브젝트가 보이게 합니다. 그래픽 드로워와 따로 켜고 끌 수 있습니다.",
			"Raises object, grass, and fog distances by 30 so objects farther away stay visible. This can be turned on or off separately from the graphics drawer.",
			"Raises object, grass, and fog distances by 30 so objects farther away stay visible. This can be turned on or off separately from the graphics drawer.",
			"Erhöht Objekt-, Gras- und Nebelentfernung jeweils um 30, damit weiter entfernte Objekte sichtbar bleiben. Dies lässt sich getrennt vom Grafik-Drawer ein- und ausschalten.",
			"物体、草、霧の距離をそれぞれ30伸ばし、より遠くのオブジェクトが見えるようにします。グラフィックドロワーとは別にオンオフできます。",
			"把物件、草地和霧的距離各增加 30，讓更遠的物件保持可見。可與圖形繪製器分開開關。",
			"把物体、草地和雾的距离各增加 30，让更远的物体保持可见。可与图形绘制器分开开关。",
			"Увеличивает дальность объектов, травы и тумана на 30, чтобы более далёкие объекты оставались видимыми. Включается и выключается отдельно от графического отрисовщика.",
			"Augmente de 30 les distances des objets, de l'herbe et du brouillard pour que les objets plus lointains restent visibles. S'active et se désactive séparément du moteur de rendu.",
			"Aumenta di 30 le distanze di oggetti, erba e nebbia, così gli oggetti più lontani restano visibili. Si attiva e disattiva separatamente dal drawer grafico.",
			"Aumenta en 30 las distancias de objetos, hierba y niebla para que los objetos más lejanos sigan visibles. Se activa y desactiva por separado del dibujador gráfico.",
			"Verhoogt object-, gras- en mistafstand elk met 30, zodat verder weg gelegen objecten zichtbaar blijven. Dit staat los van de grafische drawer aan of uit.",
			"Höjer avståndet för objekt, gräs och dimma med 30 så att mer avlägsna objekt förblir synliga. Kan slås på eller av separat från grafikritaren.",
			"Øker avstanden for objekter, gress og tåke med 30, slik at fjernere objekter forblir synlige. Kan slås av og på uavhengig av grafikktegneren.",
			"Øger afstanden for objekter, græs og tåge med 30, så fjernere objekter forbliver synlige. Kan slås til og fra uafhængigt af grafiktegneren.",
			"Nostaa esineiden, ruohon ja sumun etäisyyttä 30:llä, jotta kauempana olevat kohteet pysyvät näkyvissä. Tämän voi kytkeä päälle tai pois erikseen grafiikkapiirtimestä.",
			"Zvýší vzdálenost objektů, trávy a mlhy o 30, aby vzdálenější objekty zůstaly viditelné. Lze zapnout a vypnout odděleně od grafického vykreslovače.",
			"Zvýši vzdialenosť objektov, trávy a hmly o 30, aby vzdialenejšie objekty ostali viditeľné. Dá sa zapnúť a vypnúť oddelene od grafického vykresľovača.",
			"Zwiększa odległość obiektów, trawy i mgły o 30, aby dalsze obiekty pozostały widoczne. Można to włączać i wyłączać osobno od modułu rysowania grafiki.",
			"30-cal növeli a tárgyak, a fű és a köd távolságát, hogy a távolabbi objektumok láthatók maradjanak. A grafikus rajzolótól külön kapcsolható.",
			"Aumenta em 30 as distâncias de objetos, relva e nevoeiro para que objetos mais distantes permaneçam visíveis. Pode ser ligado ou desligado em separado do desenhador gráfico.");
		Add("view-files",
			"바꾸는 파일: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Geänderte Dateien: CloakNTEngine.dll", "変更するファイル: CloakNTEngine.dll", "變更的檔案: CloakNTEngine.dll", "更改的文件: CloakNTEngine.dll", "Изменяемые файлы: CloakNTEngine.dll",
			"Fichiers modifiés : CloakNTEngine.dll", "File modificati: CloakNTEngine.dll", "Archivos cambiados: CloakNTEngine.dll", "Gewijzigde bestanden: CloakNTEngine.dll", "Ändrade filer: CloakNTEngine.dll", "Endrede filer: CloakNTEngine.dll", "Ændrede filer: CloakNTEngine.dll", "Muutetut tiedostot: CloakNTEngine.dll",
			"Měněné soubory: CloakNTEngine.dll", "Menené súbory: CloakNTEngine.dll", "Zmieniane pliki: CloakNTEngine.dll", "Módosított fájlok: CloakNTEngine.dll", "Ficheiros alterados: CloakNTEngine.dll");
		Add("more-below",
			"▼  아래에 기능이 더 있습니다",
			"▼  More options below",
			"▼  More options below",
			"▼  Weitere Optionen unten",
			"▼  下に機能がまだあります",
			"▼  下方還有功能",
			"▼  下方还有功能",
			"▼  Ниже есть ещё функции",
			"▼  D'autres options plus bas",
			"▼  Altre opzioni più sotto",
			"▼  Hay más opciones abajo",
			"▼  Meer opties hieronder",
			"▼  Fler alternativ nedanför",
			"▼  Flere valg nedenfor",
			"▼  Flere valgmuligheder nedenfor",
			"▼  Alla on lisää toimintoja",
			"▼  Další funkce jsou níže",
			"▼  Ďalšie funkcie sú nižšie",
			"▼  Poniżej są kolejne funkcje",
			"▼  Lent további funkciók vannak",
			"▼  Há mais opções abaixo");
		Add("cross-title",
			"크로스헤어 투명", "See-through crosshair", "See-through crosshair", "Transparentes Fadenkreuz", "半透明の照準", "半透明準星", "半透明准星", "Полупрозрачный прицел",
			"Viseur transparent", "Mirino trasparente", "Mira transparente", "Doorzichtig vizier", "Genomskinligt sikte", "Gjennomsiktig sikte", "Gennemsigtigt sigte", "Läpinäkyvä tähtäin",
			"Průhledný zaměřovač", "Priehľadný zameriavač", "Przezroczysty celownik", "Áttetsző célkereszt", "Mira transparente");
		Add("cross-summary",
			"크로스헤어를 50% 투명하게 해서 그 뒤의 적이 보이게 합니다.",
			"Makes the crosshair 50% transparent so enemies behind it stay visible.",
			"Makes the crosshair 50% transparent so enemies behind it stay visible.",
			"Macht das Fadenkreuz zu 50 % transparent, damit Gegner dahinter sichtbar bleiben.",
			"照準を50%透明にし、その後ろの敵が見えるようにします。",
			"把準星改成 50% 透明，讓後面的敵人保持可見。",
			"把准星改成 50% 透明，让后面的敌人保持可见。",
			"Делает прицел на 50% прозрачным, чтобы враги за ним оставались видны.",
			"Rend le viseur transparent à 50 % pour que les ennemis derrière restent visibles.",
			"Rende il mirino trasparente al 50% così i nemici dietro restano visibili.",
			"Hace la mira un 50% transparente para que los enemigos detrás sigan visibles.",
			"Maakt het vizier 50% transparant zodat vijanden erachter zichtbaar blijven.",
			"Gör siktet 50 % genomskinligt så att fiender bakom syns.",
			"Gjør siktet 50 % gjennomsiktig slik at fiender bak forblir synlige.",
			"Gør sigtet 50 % gennemsigtigt, så fjender bagved forbliver synlige.",
			"Tekee tähtäimestä 50 % läpinäkyvän, jotta sen takana olevat viholliset näkyvät.",
			"Zprůhlední zaměřovač o 50 %, aby nepřátelé za ním zůstali vidět.",
			"Spriehľadní zameriavač o 50 %, aby nepriatelia za ním ostali viditeľní.",
			"Ustawia celownik na 50% przezroczystości, aby wrogowie za nim byli widoczni.",
			"50%-ban áttetszővé teszi a célkeresztet, hogy a mögötte lévő ellenség látható maradjon.",
			"Torna a mira 50% transparente para que os inimigos atrás dela continuem visíveis.");
		Add("cross-files",
			"바꾸는 파일: Gui2\\Textures\\s_gui_menu.dds", "Files changed: Gui2\\Textures\\s_gui_menu.dds", "Files changed: Gui2\\Textures\\s_gui_menu.dds", "Geänderte Dateien: Gui2\\Textures\\s_gui_menu.dds", "変更するファイル: Gui2\\Textures\\s_gui_menu.dds", "變更的檔案: Gui2\\Textures\\s_gui_menu.dds", "更改的文件: Gui2\\Textures\\s_gui_menu.dds", "Изменяемые файлы: Gui2\\Textures\\s_gui_menu.dds",
			"Fichiers modifiés : Gui2\\Textures\\s_gui_menu.dds", "File modificati: Gui2\\Textures\\s_gui_menu.dds", "Archivos cambiados: Gui2\\Textures\\s_gui_menu.dds", "Gewijzigde bestanden: Gui2\\Textures\\s_gui_menu.dds", "Ändrade filer: Gui2\\Textures\\s_gui_menu.dds", "Endrede filer: Gui2\\Textures\\s_gui_menu.dds", "Ændrede filer: Gui2\\Textures\\s_gui_menu.dds", "Muutetut tiedostot: Gui2\\Textures\\s_gui_menu.dds",
			"Měněné soubory: Gui2\\Textures\\s_gui_menu.dds", "Menené súbory: Gui2\\Textures\\s_gui_menu.dds", "Zmieniane pliki: Gui2\\Textures\\s_gui_menu.dds", "Módosított fájlok: Gui2\\Textures\\s_gui_menu.dds", "Ficheiros alterados: Gui2\\Textures\\s_gui_menu.dds");
		Add("jump-title",
			"점프 개선", "Variable jump", "Variable jump", "Variabler Sprung", "ジャンプ改善", "跳躍改善", "跳跃改善", "Улучшенный прыжок",
			"Saut variable", "Salto variabile", "Salto variable", "Variabele sprong", "Variabelt hopp", "Variabelt hopp", "Variabelt hop", "Muuttuva hyppy",
			"Proměnlivý skok", "Premenlivý skok", "Zmienny skok", "Változó ugrás", "Salto variável");
		Add("jump-summary",
			"점프 키에서 손을 떼면 상승이 멈춥니다. 짧게 누르면 낮게 뛰고, 계속 누르면 기존 높이의 약 2배까지 올라갑니다.",
			"A short jump-key press hops low. Holding the key raises the jump up to twice the original height. Jump height follows how long the key is held.",
			"A short jump-key press hops low. Holding the key raises the jump up to twice the original height. Jump height follows how long the key is held.",
			"Kurzes Drücken der Sprungtaste springt niedrig. Halten hebt den Sprung bis auf die doppelte ursprüngliche Höhe. Die Höhe folgt der Haltedauer.",
			"ジャンプキーを短く押すと低く跳び、長く押すと元の2倍の高さまで上がります。押している時間で高さが変わります。",
			"短按跳躍鍵會跳得較低，長按最高可到原本的 2 倍高度。高度隨按住的時間改變。",
			"短按跳跃键会跳得较低，长按最高可到原本的 2 倍高度。高度随按住的时间改变。",
			"Короткое нажатие даёт низкий прыжок. Удержание поднимает прыжок до двойной исходной высоты. Высота зависит от времени удержания.",
			"Un appui court saute bas. Maintenir la touche monte jusqu'au double de la hauteur d'origine. La hauteur suit la durée d'appui.",
			"Una pressione breve salta basso. Tenere premuto alza il salto fino al doppio dell'altezza originale. L'altezza segue la durata della pressione.",
			"Una pulsación corta salta bajo. Mantener la tecla sube el salto hasta el doble de la altura original. La altura sigue el tiempo pulsado.",
			"Kort indrukken springt laag. Inhouden verhoogt de sprong tot tweemaal de oorspronkelijke hoogte. De hoogte volgt hoe lang de toets wordt ingehouden.",
			"Ett kort tryck hoppar lågt. Hålls tangenten inne höjs hoppet upp till dubbla ursprungshöjden. Höjden följer hur länge tangenten hålls.",
			"Et kort trykk hopper lavt. Holdes tasten inne, økes hoppet opp til dobbel opprinnelig høyde. Høyden følger hvor lenge tasten holdes.",
			"Et kort tryk hopper lavt. Holdes tasten nede, hæves hoppet op til det dobbelte af den oprindelige højde. Højden følger, hvor længe tasten holdes.",
			"Lyhyt painallus hyppää matalalle. Näppäimen pitäminen nostaa hypyn enintään kaksinkertaiseen alkuperäiseen korkeuteen. Korkeus seuraa painalluksen kestoa.",
			"Krátké stisknutí skočí nízko. Držení zvedne skok až na dvojnásobek původní výšky. Výška sleduje dobu držení.",
			"Krátke stlačenie skočí nízko. Držanie zdvihne skok až na dvojnásobok pôvodnej výšky. Výška sleduje čas držania.",
			"Krótkie naciśnięcie daje niski skok. Przytrzymanie podnosi skok do dwukrotności pierwotnej wysokości. Wysokość zależy od czasu przytrzymania.",
			"A rövid lenyomás alacsonyat ugrik. A billentyű nyomva tartása az eredeti magasság kétszereséig emeli az ugrást. A magasság a nyomva tartás idejét követi.",
			"Um toque curto salta baixo. Manter a tecla sobe o salto até ao dobro da altura original. A altura segue o tempo em que a tecla fica premida.");
		Add("jump-files",
			"바꾸는 파일: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Geänderte Dateien: CloakNTEngine.dll", "変更するファイル: CloakNTEngine.dll", "變更的檔案: CloakNTEngine.dll", "更改的文件: CloakNTEngine.dll", "Изменяемые файлы: CloakNTEngine.dll",
			"Fichiers modifiés : CloakNTEngine.dll", "File modificati: CloakNTEngine.dll", "Archivos cambiados: CloakNTEngine.dll", "Gewijzigde bestanden: CloakNTEngine.dll", "Ändrade filer: CloakNTEngine.dll", "Endrede filer: CloakNTEngine.dll", "Ændrede filer: CloakNTEngine.dll", "Muutetut tiedostot: CloakNTEngine.dll",
			"Měněné soubory: CloakNTEngine.dll", "Menené súbory: CloakNTEngine.dll", "Zmieniane pliki: CloakNTEngine.dll", "Módosított fájlok: CloakNTEngine.dll", "Ficheiros alterados: CloakNTEngine.dll");
		Add("trace-title",
			"플레이어 총알 궤적", "Player bullet trail", "Player bullet trail", "Eigene Geschossspur", "プレイヤーの弾道", "玩家彈道", "玩家弹道", "След пуль игрока",
			"Traînée des balles du joueur", "Scia dei proiettili del giocatore", "Estela de las balas del jugador", "Kogelspoor van de speler", "Spelarens kulspår", "Spillerens kulespor", "Spillerens kuglespor", "Pelaajan luotijälki",
			"Stopa střel hráče", "Stopa striel hráča", "Ślad pocisków gracza", "A játékos lövedéknyoma", "Rasto das balas do jogador");
		Add("trace-summary",
			"일반탄이나 산탄을 쏘면 명중 여부와 관계없이 총구 근처에서 발사 방향으로 짧은 빛줄기가 보입니다. 실제 탄속과 명중 판정은 바뀌지 않습니다.",
			"Draws a short streak toward the firing direction for bullets and buckshot, even on misses. Bullet speed and hit detection are unchanged.",
			"Draws a short streak toward the firing direction for bullets and buckshot, even on misses. Bullet speed and hit detection are unchanged.",
			"Zeigt die vorhandene Geschossspur auch für eigene Schüsse, dieselbe Spur, die Gegner bereits nutzen. Der ursprüngliche Ego-Pfad entfernt die Spur, sobald der Schuss trifft.",
			"自分の射撃にも、敵が撃つときと同じ既存の弾道を表示します。元の一人称処理は着弾するとその弾道をすぐ消します。",
			"讓自己射出的子彈也顯示敵人射擊時已有的彈道。原本的第一人稱處理會在命中時立刻拿掉那條彈道。",
			"让自己射出的子弹也显示敌人射击时已有的弹道。原本的第一人称处理会在命中时立刻去掉那条弹道。",
			"Показывает уже существующий след пули и для ваших выстрелов, тот же след, что уже виден у врагов. Исходный вид от первого лица убирает след сразу при попадании.",
			"Affiche la traînée de balle existante aussi pour vos tirs, la même que celle des ennemis. Le traitement à la première personne d'origine retire cette traînée dès que le tir touche.",
			"Mostra la scia del proiettile già presente anche per i propri colpi, la stessa usata dai nemici. Il percorso in prima persona originale toglie la scia appena il colpo va a segno.",
			"Muestra la estela de bala existente también en tus disparos, la misma que ya usan los enemigos. El camino en primera persona original quita esa estela en cuanto el disparo impacta.",
			"Toont het bestaande kogelspoor ook voor eigen schoten, hetzelfde spoor dat vijanden al gebruiken. Het oorspronkelijke eerstepersoonspad verwijdert dat spoor zodra het schot raakt.",
			"Visar det befintliga kulspåret även för egna skott, samma spår som fiender redan använder. Den ursprungliga förstapersonsvägen tar bort spåret så fort skottet träffar.",
			"Viser det eksisterende kulesporet også for egne skudd, det samme sporet fiender allerede bruker. Den opprinnelige førstepersonsbanen fjerner sporet så snart skuddet treffer.",
			"Viser det eksisterende kuglespor også for egne skud, det samme spor som fjender allerede bruger. Den oprindelige førstepersonsbane fjerner sporet, så snart skuddet rammer.",
			"Näyttää olemassa olevan luotijäljen myös omissa laukauksissa, saman jäljen jota viholliset jo käyttävät. Alkuperäinen ensimmäisen persoonan käsittely poistaa jäljen heti osumasta.",
			"Zobrazí existující stopu střely i u vlastních výstřelů, stejnou stopu, jakou už používají nepřátelé. Původní zpracování z první osoby stopu odstraní hned při zásahu.",
			"Zobrazí existujúcu stopu strely aj pri vlastných výstreloch, rovnakú stopu, akú už používajú nepriatelia. Pôvodné spracovanie z prvej osoby stopu odstráni hneď pri zásahu.",
			"Pokazuje istniejący ślad pocisku także przy własnych strzałach, ten sam ślad, którego już używają wrogowie. Pierwotna obsługa z pierwszej osoby usuwa ślad zaraz po trafieniu.",
			"A saját lövéseknél is megjeleníti a már meglévő lövedéknyomot, ugyanazt, amelyet az ellenség már használ. Az eredeti belső nézetes út a találatkor azonnal eltünteti a nyomot.",
			"Mostra o rasto de bala existente também nos seus disparos, o mesmo rasto que os inimigos já usam. O caminho original em primeira pessoa remove esse rasto assim que o disparo acerta.");
		Add("trace-files",
			"바꾸는 파일: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Files changed: CloakNTEngine.dll", "Geänderte Dateien: CloakNTEngine.dll", "変更するファイル: CloakNTEngine.dll", "變更的檔案: CloakNTEngine.dll", "更改的文件: CloakNTEngine.dll", "Изменяемые файлы: CloakNTEngine.dll",
			"Fichiers modifiés : CloakNTEngine.dll", "File modificati: CloakNTEngine.dll", "Archivos cambiados: CloakNTEngine.dll", "Gewijzigde bestanden: CloakNTEngine.dll", "Ändrade filer: CloakNTEngine.dll", "Endrede filer: CloakNTEngine.dll", "Ændrede filer: CloakNTEngine.dll", "Muutetut tiedostot: CloakNTEngine.dll",
			"Měněné soubory: CloakNTEngine.dll", "Menené súbory: CloakNTEngine.dll", "Zmieniane pliki: CloakNTEngine.dll", "Módosított fájlok: CloakNTEngine.dll", "Ficheiros alterados: CloakNTEngine.dll");
		Add("live-note",
			"F1: 무적\r\nF2: 체력 500\r\nF3: 탄약과 수류탄 채우기.",
			"F1: Invincibility\r\nF2: Health 500\r\nF3: Refill ammo and grenades",
			"F1: Invincibility\r\nF2: Health 500\r\nF3: Refill ammo and grenades",
			"F1: Unverwundbar\r\nF2: Gesundheit 500\r\nF3: Munition und Granaten auffüllen",
			"F1: 無敵\r\nF2: 体力 500\r\nF3: 弾薬と手榴弾を補充",
			"F1: 無敵\r\nF2: 體力 500\r\nF3: 補充彈藥與手榴彈",
			"F1: 无敌\r\nF2: 体力 500\r\nF3: 补充弹药和手榴弹",
			"F1: Неуязвимость\r\nF2: Здоровье 500\r\nF3: Пополнить патроны и гранаты",
			"F1: Invincibilité\r\nF2: Santé 500\r\nF3: Recharger munitions et grenades",
			"F1: Invulnerabilità\r\nF2: Salute 500\r\nF3: Ricarica munizioni e granate",
			"F1: Invulnerabilidad\r\nF2: Salud 500\r\nF3: Recargar munición y granadas",
			"F1: Onkwetsbaar\r\nF2: Gezondheid 500\r\nF3: Munitie en granaten aanvullen",
			"F1: Osårbar\r\nF2: Hälsa 500\r\nF3: Fyll på ammunition och granater",
			"F1: Usårbar\r\nF2: Helse 500\r\nF3: Fyll på ammunisjon og granater",
			"F1: Usårlig\r\nF2: Helbred 500\r\nF3: Fyld ammunition og granater op",
			"F1: Kuolemattomuus\r\nF2: Terveys 500\r\nF3: Täytä ammukset ja kranaatit",
			"F1: Nesmrtelnost\r\nF2: Zdraví 500\r\nF3: Doplnit munici a granáty",
			"F1: Nesmrteľnosť\r\nF2: Zdravie 500\r\nF3: Doplniť muníciu a granáty",
			"F1: Nieśmiertelność\r\nF2: Zdrowie 500\r\nF3: Uzupełnij amunicję i granaty",
			"F1: Sebezhetetlenség\r\nF2: Életerő 500\r\nF3: Lőszer és gránátok feltöltése",
			"F1: Invencibilidade\r\nF2: Saúde 500\r\nF3: Recarregar munição e granadas");
		Add("err-options-off",
			"옵션 해제 실패 ", "Could not restore options ", "Could not restore options ", "Optionen konnten nicht wiederhergestellt werden ", "オプションを戻せませんでした ", "無法還原選項 ", "无法还原选项 ", "Не удалось вернуть параметры ",
			"Impossible de restaurer les options ", "Impossibile ripristinare le opzioni ", "No se pudieron restaurar las opciones ", "Opties konden niet worden hersteld ", "Kunde inte återställa alternativen ", "Kunne ikke gjenopprette valgene ", "Kunne ikke gendanne indstillingerne ", "Asetuksia ei voitu palauttaa ",
			"Volby se nepodařilo obnovit ", "Voľby sa nepodarilo obnoviť ", "Nie udało się przywrócić opcji ", "A beállításokat nem sikerült visszaállítani ", "Não foi possível restaurar as opções ");
		Add("err-not-ours",
			" 이 이 프로그램 것이 아니라서 지우지 않았습니다.", " was not created by this program, so it was left in place.", " was not created by this program, so it was left in place.", " wurde nicht von diesem Programm erstellt und bleibt erhalten.", " はこのプログラムが作ったものではないため、残しました。", " 不是這個程式建立的，因此保留下來。", " 不是这个程序创建的，因此保留下来。", " создан не этой программой, поэтому оставлен.", " n'a pas été créé par ce programme, il a été conservé.", " non è stato creato da questo programma, quindi è stato lasciato.", " no fue creado por este programa, así que se dejó.", " is niet door dit programma gemaakt en is blijven staan.", " skapades inte av det här programmet och lämnades kvar.", " ble ikke laget av dette programmet og ble stående.", " blev ikke oprettet af dette program og blev efterladt.", " ei ole tämän ohjelman tekemä, joten se jätettiin paikalleen.", " nevytvořil tento program, proto zůstal.", " nevytvoril tento program, preto zostal.", " nie został utworzony przez ten program, więc został.", " nem ez a program hozta létre, ezért megmaradt.", " não foi criado por este programa, por isso ficou.");
		Add("err-pack",
			"트레이너 안의 패치 파일을 찾지 못했습니다: ", "A patch file inside the trainer is missing: ", "A patch file inside the trainer is missing: ", "Eine Patch-Datei im Trainer fehlt: ", "トレーナー内のパッチファイルが見つかりません: ", "找不到訓練程式內的修補檔: ", "找不到训练程序内的修补文件: ", "Внутри трейнера нет файла патча: ", "Un fichier de patch manque dans l'outil : ", "Manca un file di patch nello strumento: ", "Falta un archivo de parche dentro de la herramienta: ", "Een patchbestand in de trainer ontbreekt: ", "En patchfil i tränaren saknas: ", "En patchfil i treneren mangler: ", "En patchfil i træneren mangler: ", "Trainerin sisällä oleva päivitystiedosto puuttuu: ", "V trenéru chybí soubor záplaty: ", "V tréneri chýba súbor záplaty: ", "Brakuje pliku poprawki w trenerze: ", "Hiányzik egy javítófájl a trainerből: ", "Falta um ficheiro de patch dentro do treinador: ");
		Add("err-gui-missing",
			"없는 파일: ", "Missing file: ", "Missing file: ", "Fehlende Datei: ", "見つからないファイル: ", "缺少檔案: ", "缺少文件: ", "Нет файла: ", "Fichier manquant : ", "File mancante: ", "Archivo que falta: ", "Ontbrekend bestand: ", "Saknad fil: ", "Manglende fil: ", "Manglende fil: ", "Puuttuva tiedosto: ", "Chybějící soubor: ", "Chýbajúci súbor: ", "Brakujący plik: ", "Hiányzó fájl: ", "Ficheiro em falta: ");

		Err("짧은 점프가 너무 멉니다.", "A short jump is too far.");
		Err("엔진 DLL이 없습니다.", "The engine DLL is missing.");
		Err("마우스 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The mouse code is not the expected bytes. The patch stopped.");
		Err("빈 코드 공간이 아닙니다.", "The code space is not empty.");
		Err("옵션 화면 형식이 예상과 다릅니다.", "The options screen is not the expected layout.");
		Err("옵션 적용 항목을 찾지 못했습니다.", "The options apply block was not found.");
		Err("그래픽 화면 형식이 예상과 다릅니다.", "The graphics screen is not the expected layout.");
		Err("Gui2\\options.xml 이 이미 있어서 덮어쓰지 않았습니다.", "Gui2\\options.xml already exists, so it was not overwritten.");
		Err("이 프로그램이 만든 그래픽 화면이 아니라서 지우지 않았습니다.", "The graphics screen was not created by this program, so it was left in place.");
		Err("이 프로그램이 만든 옵션 화면이 아니라서 지우지 않았습니다.", "The options screen was not created by this program, so it was left in place.");
		Err("이 프로그램이 만든 파일이 아니라서 지우지 않았습니다.", "That file was not created by this program, so it was left in place.");
		Err("압축 방식이 다릅니다.", "The compression method is different.");
		Err("프레임 시계 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The frame clock code is not the expected bytes. The patch stopped.");
		Err("이전 프레임 패치가 예상과 다릅니다. 패치를 중단했습니다.", "An older frame patch is not the expected bytes. The patch stopped.");
		Err("코드 섹션 크기가 예상과 다릅니다.", "The code section size is not the expected size.");
		Err("코드 동굴이 섹션을 넘습니다.", "The code cave runs past the section.");
		Err("혈흔 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The blood check is not the expected bytes. The patch stopped.");
		Err("피격 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The hit check is not the expected bytes. The patch stopped.");
		Err("피격 판정 코드가 예상과 다릅니다.", "The hit check is not the expected bytes.");
		Err("무기 목록에서 M2 줄을 찾지 못했습니다.", "The M2 line was not found in the weapon list.");
		Err("사망 고어 호출 뒤 스택 정리가 남아 있습니다.", "A stack cleanup is still sitting after the death gore call.");
		Err("고어 코드 공간이 부족합니다.", "There is not enough room for the gore code.");
		Err("절단 코드 구역이 없습니다.", "The dismemberment section is missing.");
		Err("엔진 구역 구성이 예상과 다릅니다.", "The engine sections are not the expected layout.");
		Err("엔진 헤더에 절단 구역을 넣을 자리가 없습니다.", "The engine header has no room for the dismemberment section.");
		Err("절단 코드가 구역을 넘습니다.", "The dismemberment code runs past its section.");
		Err("고어 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The gore check is not the expected bytes. The patch stopped.");
		Err("절단 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The dismemberment check is not the expected bytes. The patch stopped.");
		Err("문 충돌 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The door collision code is not the expected bytes. The patch stopped.");
		Err("시체 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The corpse check is not the expected bytes. The patch stopped.");
		Err("로딩 보호 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The loading protection code is not the expected bytes. The patch stopped.");
		Err("로딩 보호 구역이 없습니다.", "The loading protection section is missing.");
		Err("엔진 이미지 크기가 예상과 다릅니다.", "The engine image size is not the expected size.");
		Err("엔진 헤더에 로딩 보호 구역을 넣을 자리가 없습니다.", "The engine header has no room for the loading protection section.");
		Err("로딩 보호 코드가 구역을 넘습니다.", "The loading protection code runs past its section.");
		Err("d3d9.dll 이 이미 있어서 덮어쓰지 않았습니다.", "d3d9.dll already exists, so it was not overwritten.");
		Err("dgVoodoo.conf 가 이미 있어서 덮어쓰지 않았습니다.", "dgVoodoo.conf already exists, so it was not overwritten.");
		Err("d3d9.dll 이 이 프로그램 것이 아니라서 지우지 않았습니다.", "d3d9.dll was not created by this program, so it was left in place.");
		Err("dgVoodoo.conf 가 이 프로그램 것이 아니라서 지우지 않았습니다.", "dgVoodoo.conf was not created by this program, so it was left in place.");
		Err("키보드 입력 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The keyboard input code is not the expected bytes. The patch stopped.");
		Err("키 설정에서 무기 전환 항목을 찾지 못했습니다.", "The weapon switch entry was not found in the key settings.");
		Err("1.1 패치는 되돌릴 수 없습니다.", "The 1.1 patch cannot be undone.");
		Err("트레이너 안의 1.1 패치 파일이 예상과 다릅니다.", "The 1.1 patch file inside the trainer is not the expected file.");
		Err("Data\\patch01_01.fs 가 이미 있어서 덮어쓰지 않았습니다.", "Data\\patch01_01.fs already exists, so it was not overwritten.");
		Err("먼저 1.1 패치를 적용해야 합니다.", "Apply the 1.1 patch first.");
		Err("가시거리 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The view distance code is not the expected bytes. The patch stopped.");
		Err("가시거리 구역이 없습니다.", "The view distance section is missing.");
		Err("엔진 헤더에 가시거리 구역을 넣을 자리가 없습니다.", "The engine header has no room for the view distance section.");
		Err("가시거리 코드가 구역을 넘습니다.", "The view distance code runs past its section.");
		Err("Gui2\\hud.xml 이 이미 있어서 덮어쓰지 않았습니다.", "Gui2\\hud.xml already exists, so it was not overwritten.");
		Err("크로스헤어 화면 형식이 예상과 다릅니다.", "The crosshair screen is not the expected layout.");
		Err("총알 궤적 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The bullet trail code is not the expected bytes. The patch stopped.");
		Err("점프 코드가 예상과 다릅니다. 패치를 중단했습니다.", "The jump code is not the expected bytes. The patch stopped.");
		Err("점프 구역이 없습니다.", "The jump section is missing.");
		Err("엔진 헤더에 점프 구역을 넣을 자리가 없습니다.", "The engine header has no room for the jump section.");
		Err("점프 코드가 구역을 넘습니다.", "The jump code runs past its section.");
	}

	private static void Add(string key, params string[] values)
	{
		if (values.Length != Codes.Length) throw new Exception(key + " " + values.Length);
		Text[key] = values;
	}

	private static void Err(string ko, string en)
	{
		string[] row = new string[Codes.Length];
		row[0] = ko;
		for (int i = 1; i < row.Length; i++) row[i] = en;
		Errors[ko] = row;
	}
}
