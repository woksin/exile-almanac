namespace ExileAlmanac.Journal.LogFile.Reading;

/// <summary>Class names from RePoE's characters and ascendancies, joined to English by id.</summary>
internal static class LocalClassNames
{
    // https://repoe-fork.github.io/poe2/ — English, German, French, Spanish, Portuguese, Russian,
    // Korean, Japanese, Thai and Traditional Chinese. Blank means the name is already English.
    const string Names = """
        Marauder|Marodeur|Maraudeur|Merodeador|Espoliador|Дикарь|머라우더|マローダー||野蠻人
        Witch|Hexe|Sorcière|Bruja|Bruxa|Ведьма|위치|ウィッチ||女巫
        Ranger|Waldläuferin|Rôdeuse|Exploradora|Patrulheira|Охотница|레인저|レンジャー||遊俠
        Duelist|Duellant|Duelliste|Duelista|Duelista|Дуэлянт|듀얼리스트|デュエリスト||決鬥者
        Shadow|Schatten|Ombre|Sombra|Sombra|Тень|쉐도우|シャドウ||暗影刺客
        Templar|Templer|Templier|Templario|Templário|Жрец|템플러|テンプラー||聖騎士
        Warrior|Krieger|Guerrier|Guerrero|Guerreiro|Воин|워리어|ウォーリアー||戰士
        Sorceress|Zauberin|Magicienne|Hechicera|Feiticeira|Чародейка|소서리스|ソーサラー||女術者
        Huntress|Jägerin|Chasseresse|Cazadora|Caçadora|Копейщица|헌트리스|ハントレス||女獵人
        Mercenary|Söldner|Mercenaire|Mercenario|Mercenário|Наёмник|머서너리|マーセナリー||傭兵
        Monk|Mönch|Moine|Monje|Monge|Монах|몽크|モンク||僧侶
        Druid|Druide|Druide|Druida|Druida|Друид|드루이드|ドルイド||德魯伊
        Oracle|Orakel||Oráculo|Oráculo|Оракул|오라클|オラクル||天啟先知
        Shaman|Schamane|Chaman|Chamán|Xamã|Шаман|샤먼|シャーマン||狂徒薩滿
        Master at Arms|Waffenmeister|Maître d'armes|Maestro de armas|Mestre de Armas|Мастер оружия|마스터 앳 암즈|武具マスター||萬兵之主
        Knight|Ritter|Chevalier|Caballero|Cavaleiro|Рыцарь|나이트|ナイト||斷罪驍騎
        Amazon|Amazone|Amazone|Amazona|Amazona|Амазонка|아마존|アマゾン||亞馬遜
        Spirit Walker|Geistläuferin|Marcheuse spirituelle|Caminante espiritual|Andarilha Espiritual|Ходящая среди духов|스피릿 워커|スピリットウォーカー||魂靈行者
        Ritualist|Ritualistin|Ritualiste|Ritualista|Ritualista|Ритуалист|리추얼리스트|リチュアリスト||儀式行者
        Tactician|Taktiker|Tacticien|Estratega|Estrategista|Тактик|택티션|タクティシャン||智勇軍師
        Witchhunter|Hexenjäger|Chasseur de sorcières|Cazador de brujas|Caçador de Bruxas|Охотник на ведьм|위치헌터|ウィッチハンター||女巫獵人
        Gemling Legionnaire|Gemmling-Legionär|Légionnaire Serti|Legionario gemita|Legionário Gemante|Легионер каменитов|젬링 리저네어|ジェムリングリージョネア||古靈軍團
        Martial Artist|Meister der Kampfkunst|Artiste martial|Artista marcial|Artista Marcial|Мастер боевых искусств|마셜 아티스트|マーシャルアーティスト||武聖
        Invoker|Heraufbeschwörer|Évocateur|Invocador|Invocador|Заклинатель стихий|인보커|インヴォーカー||祈靈者
        Acolyte of Chayula|Akolyth von Chayula|Acolyte de Chayula|Acólito de Chayula|Acólito de Chayula|Служитель Чаюлы|애컬라이트 오브 차율라|チャユラの信奉者||夏烏拉侍僧
        Deadeye|Scharfschützin|Sagittaire|Tiradora|Atiradora|Снайпер|데드아이|デッドアイ||銳眼
        Pathfinder|Pfadfinderin|Exploratrice|Rastreadora|Desbravadora|Следопыт|패스파인더|パスファインダー||追獵者
        Assassin|Assassine||Asesino|Assassino|Убийца|어쌔신|アサシン||刺客
        Infiltrator|Spion|Infiltrateur|Infiltrado|Infiltrador|Лазутчик|인필트레이터|インフィルトレイター||潛伏者
        Stormweaver|Sturmweberin|Tisseuse d'orages|Tejetormentas|Tempesta|Ткач бурь|스톰위버|ストームウィーバー||風暴編織者
        Chronomancer|Chronomantin|Chronomancienne|Cronomante|Cronomante|Хрономант|크로노맨서|クロノマンサー||時空幻術師
        Disciple of Varashta|Jüngerin von Varashta|Disciple de Varashta|Discípula de Varashta|Discípula de Varashta|Ученица Варашты|디사이플 오브 바라시타|ヴァラシュタの弟子||瓦拉什塔門徒
        Titan|||Titán|Titã|Титан|타이탄|タイタン||泰坦
        Warbringer|Kriegsbringer|Héraut de la guerre|Adalid de guerra|Arauto da Guerra|Вестник войны|워브링어|ウォーブリンガー||戰爭使者
        Smith of Kitava|Schmied von Kitava|Forgeron de Kitava|Herrero de Kitava|Ferreiro de Kitava|Кузнец Китавы|스미스 오브 키타바|キタヴァの鍛冶屋||奇塔弗工匠
        Infernalist|Infernalistin|Infernaliste|Infernalista|Infernalista|Инферналист|인퍼널리스트|インファーナリスト||獄火師
        Blood Mage|Blutmagierin|Mage de sang|Maga de sangre|Maga Sangrenta|Маг крови|블러드 메이지|ブラッドメイジ||血法師
        Lich||Liche|Liche||Лич|리치|リッチ||巫妖
        Abyssal Lich|Abgründiger Lich|Liche abyssale|Liche abisal|Lich Abissal|Лич Бездны|심연의 리치|アビサルリッチ||深淵妖巫
        """;

    static readonly Dictionary<string, string>[] _englishByLocale = Build();

    internal static string InEnglish(int locale, string name) =>
        locale > 0 && locale < _englishByLocale.Length ? _englishByLocale[locale].GetValueOrDefault(name, name) : name;

    static Dictionary<string, string>[] Build()
    {
        var locales = Enumerable.Range(0, 10).Select(_ => new Dictionary<string, string>(StringComparer.Ordinal)).ToArray();
        foreach (var line in Names.Split('\n'))
        {
            var names = line.TrimEnd('\r').Split('|');
            for (var locale = 1; locale < names.Length; locale++)
                if (names[locale].Length > 0)
                    locales[locale].Add(names[locale], names[0]);
        }
        return locales;
    }
}
