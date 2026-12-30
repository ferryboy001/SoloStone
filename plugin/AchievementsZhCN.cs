using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Presentation only. Never replace achievement ids or names in a save or catalog lookup.
// Boss, hero, card back, chapter, expansion and UI terms below are aligned with official CN 37.2 dbf.unity3d & Strings/zhCN/*.txt.
// SoloStone-original feat titles/conditions/eligibility notes have no Blizzard equivalents and follow CN Hearthstone terminology.
internal static class AchievementsZhCN
{
    internal static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // Categories (official ACHIEVEMENT_CATEGORY: Progression=生涯, Gameplay=游戏, Collection=收藏; Classes & Decks / Modes are SoloStone-original)
        { "Progression", "生涯" },
        { "Gameplay", "游戏" },
        { "Classes & Decks", "职业与套牌" },
        { "Collection", "收藏" },
        { "Modes", "模式" },

        // Subcategories & track sections
        { "Career", "生涯" },
        { "Ranked", "排名模式" },
        { "Regular Arena", "普通竞技模式" },
        { "Classic Arena", "经典竞技模式" },
        { "Underground Arena", "地下竞技场" },
        { "Dungeon Run", "地下城冒险" },
        { "Signature Feats", "招牌事迹" },
        { "Match Feats", "对战事迹" },
        { "Class Challenges", "职业挑战" },
        { "Deck Challenges", "套牌挑战" },
        { "Library", "典藏" },
        { "Monster Hunt", "怪物狩猎" },
        { "The Dalaran Heist", "达拉然大劫案" },
        { "Tombs of Terror", "古墓惊魂" },
        { "Solo Brawls", "单人乱斗" },
        { "Couch Co-op", "本地双人合作" },
        { "All classes", "全部职业" },
        { "Level rewards", "等级奖励" },
        { "Card Mastery", "卡牌精通" },
        { "Golden hero", "金色英雄" },
        { "Honored portrait", "荣誉头像" },
        { "Portrait", "英雄头像" },
        { "Feats points", "事迹名望" },
        { "Recently Completed", "最近完成" },

        // Track & inspection boilerplate
        { "Win with this card in your personal Ranked or Casual deck (at least four turns; no concessions).",
          "在排名模式或休闲模式中使用包含此牌的个人套牌获胜（至少4个回合且未认输）。" },
        { "Granted automatically through progression. No claim needed.",
          "随进度自动发放，无需手动领取。" },
        { "Only wins in the specified Arena mode count. Debug games do not count.",
          "仅计入指定竞技模式的胜场。调试对局不计入。" },
        { "Completed Dungeon Runs count. Debug scenarios do not count.",
          "计入已通关的地下城冒险。调试场景不计入。" },
        { "Completed Monster Hunts and their Final Challenge count. Debug scenarios do not count.",
          "计入已通关的怪物狩猎及其最终挑战。调试场景不计入。" },
        { "Completed Dalaran Heist chapters count. Debug scenarios do not count.",
          "计入已通关的达拉然大劫案章节。调试场景不计入。" },
        { "Completed Tombs of Terror chapters count. Debug scenarios do not count.",
          "计入已通关的古墓惊魂章节。调试场景不计入。" },
        { "Completed Couch Co-op matches count. Debug scenarios do not count.",
          "计入已完成的本地双人合作对战。调试场景不计入。" },
        { "Completed Solo Brawl runs count. Debug scenarios do not count.",
          "计入已通关的单人乱斗。调试场景不计入。" },
        { "Collection completion uses durable owned cards. Tokens and temporarily loaned cards do not count.",
          "收藏完成度仅计算永久拥有的卡牌。衍生牌和临时借用卡牌不计入。" },
        { "Linked ladder milestones use settled ranked results. Playtests do not count.",
          "关联的天梯里程碑仅使用已结算的排名对战结果。测试对局不计入。" },
        { "Eligible world matches count. Your concessions and playtests do not count.",
          "仅计入有效的对战。主动认输和测试对局不计入。" },

        // ---- Official DBF CN names for achievement-exclusive CardBacks (CARD_BACK) ----
        { "Wyrmrest", "龙眠神殿" },
        { "End Time", "时光之末" },
        { "Stolen Thunder", "失窃的雷霆" },
        { "Warlord Draka", "督军德拉卡" },
        { "Lightforged", "光铸军团" },
        { "Book of Explorers", "探险者的故事" },
        { "Dalaran Defenders", "暗影勋章" }, // cb=168 Prize of Shadows (DBF CN)
        { "Heist Master", "全身而返" }, // cb=169 Got Away with It! (DBF CN)
        { "Titanic", "泰坦时刻" }, // cb=178 Titanic Tasks (DBF CN)
        { "Heroic Tombs", "古墓魅影" }, // cb=179 Tomb Invader (DBF CN)

        // ---- Official DBF CN names for achievement-exclusive HeroSkins & Bosses (CARD) ----
        { "Zombie Queen Scarlet", "僵尸女王斯嘉丽" },
        { "Gunglaive Kurtrus", "枪刃库尔特鲁斯" },
        { "Guff Runetotem", "古夫·符文图腾" },
        { "Hakkar the Houndmaster", "驯犬者哈卡" },
        { "Scholar Jaina", "学生吉安娜" },
        { "Lightbringer Uther", "光明使者乌瑟尔" },
        { "Field Medic Xyrella", "野外医师泽瑞拉" },
        { "Chef Scabbs", "大厨斯卡布斯" },
        { "Ten Storm Thrall", "无尽风暴萨尔" },
        { "Felheart Gul'dan", "恶魔之心古尔丹" },
        { "Tavish Stormpike", "塔维什·雷矛" },
        { "Al'Akir", "奥拉基尔" },
        { "Il'gynoth", "伊格诺斯" },
        { "Boulderfist the Ogre", "食人魔石拳" },
        { "Elise the Enlightened", "启迪者伊莉斯" },
        { "Houndmaster Shaw", "驯犬大师肖尔" },
        { "Tess Greymane", "苔丝·格雷迈恩" },
        { "Darius Crowley", "达利乌斯·克罗雷" },
        { "Toki, Time-Tinker", "时光修补匠托奇" },
        { "Toki Time-Tinker", "时光修补匠托奇" },
        { "Hagatha", "哈加莎" },
        { "Squeamlish", "斯奎丽什" },
        { "Ol' Barkeye", "老疤眼" },
        { "Rakanishu", "拉卡尼休" },
        { "George the Fallen", "堕落的乔治" },
        { "Kriziki", "克里兹奇" },
        { "Captain Eudora", "尤朵拉船长" },
        { "Vessina", "维西纳" },
        { "Tekahn", "塔卡恒" },
        { "Mr. Chu", "楚先生" },
        { "Madame Lazul", "拉祖尔女士" },
        { "Dr. Boom", "砰砰博士" },
        { "Rafaam", "拉法姆" },
        { "Archmage Khadgar", "大法师卡德加" },
        { "Reno Jackson", "雷诺·杰克逊" },
        { "Sir Finley", "芬利爵士" },
        { "Elise Starseeker", "伊莉斯·逐星" },
        { "Brann Bronzebeard", "布莱恩·铜须" },
        { "Vesh, Plague Lord of Murlocs", "维希，鱼人灾祸领主" },
        { "K'zrath, Plague Lord of Madness", "凯兹莱斯，疯狂灾祸领主" },
        { "Xatma, Plague Lord of Death", "扎特玛，死亡灾祸领主" },
        { "Icarax, Plague Lord of Wrath", "伊卡拉斯，愤怒灾祸领主" },
        { "Tekahn, Plague Lord of Flame", "塔卡恒，火焰灾祸领主" },
        { "Azari, the Devourer", "吞噬者阿扎里" },
        { "King Togwaggle", "托瓦格尔国王" },
        { "The Darkness", "黑暗之主" },
        { "Vustrasz the Ancient", "远古之龙瓦斯特拉兹" },
        { "Xol the Unscathed", "不灭者索尔" },
        { "Nefarian", "奈法利安" },

        // ---- Official ADVENTURE/WING names ----
        { "Dalaran Bank", "达拉然银行" },
        { "The Violet Hold", "紫罗兰监狱" },
        { "Streets of Dalaran", "达拉然街道" },
        { "The Underbelly", "下水道" },
        { "Blackrock Crash", "黑石山大冲撞" },

        // ---- SoloStone-original static achievement names ----
        { "Calculated.", "尽在掌握。" },
        { "Out of Cards, Not Ideas", "牌尽计未绝" },
        { "Seven-Card Pickup", "七连清场" },
        { "Thanks, I’ll Take It From Here", "谢了，归我了" },
        { "Mutually Assured Destruction", "同归于尽" },
        { "Aggressively Average", "平平无奇的强者" },
        { "Call an Ambulance…", "快叫救护车……" },
        { "Fine, I’ll Do It Myself", "好吧，我亲自上" },
        { "Absolutely Unnecessary", "完全没必要" },
        { "Death Knight — Grave Expenditure", "死亡骑士——挥霍尸体" },
        { "Demon Hunter — Face Value", "恶魔猎手——当面教训" },
        { "Druid — Ahead of the Curve", "德鲁伊——法力碾压" },
        { "Hunter — Who’s a Good Boy?", "猎人——谁是乖孩子？" },
        { "Mage — Final Exam", "法师——期末考试" },
        { "Paladin — Entry-Level Position", "圣骑士——新兵立大功" },
        { "Priest — We Can Rebuild You", "牧师——起死回生" },
        { "Rogue — Combo Meal", "潜行者——连击套餐" },
        { "Shaman — The Whole Band", "萨满祭司——图腾乐队" },
        { "Warlock — Damage Is a Resource", "术士——生命即资源" },
        { "Warrior — Good Stats for the Cost", "战士——身材真不错" },
        { "No Copies, No Problem", "宇宙无重复" },
        { "Creature Feature", "随从总动员" },
        { "Words, Not Violence", "动口不动手" },
        { "No Famous People", "平民之师" },
        { "Home Team", "本家阵容" },
        { "Neutral Ground", "中立立场" },
        { "Small Ball", "快节奏小球" },
        { "Heavy Reading", "重型读物" },
        { "One Expansion Stand", "单一扩展" },
        { "Perfect Curve", "完美曲线" },
        { "Respectfully, No.", "恕我拒绝。" },
        { "From Downtown", "超远绝杀" },
        { "Armored Division", "铁甲部队" },
        { "Untouchable", "毫发无损" },
        { "One of Everything", "各来一个" },
        { "Family Reunion", "家族聚会" },
        { "Topdecking Is a Skill", "神抽也是实力" },
        { "Hostile Takeover", "恶意收购" },
        { "No Time to Explain", "没时间解释了" },
        { "Running on Fumes", "油尽灯枯" },
        { "Population Boom", "人口爆炸" },
        { "Acceptable Losses", "可接受的损失" },
        { "No Touching", "不许动" },
        { "Chain Reaction", "连锁反应" },
        { "Power Trip", "技能压制" },
        { "Pocket-Sized Problem", "小身材大麻烦" },
        { "Not Today", "今天不行" },
        { "Special Delivery", "专递惊喜" },
        { "Borrowed Time", "借来的时间" },
        { "Return to Sender", "原物奉还" },
        { "A Hundred Good Games", "百战成名" },
        { "Class Act", "全职业大师" },
        { "Well Read", "博览群书" },
        { "The Board Is a Workplace Hazard", "战场危险" },
        { "The Complete Works", "全集收藏" },
        { "World Tour", "世界巡游" },
        { "Made to Measure", "量身定制" },
        { "Welcome to Legend", "传说新星" },
        { "Among the Hundred", "百强之列" },
        { "There Can Be Only One", "唯我独尊" },
        { "Signed and Sealed", "异画初体验" },
        { "Diamond Standard", "钻石标准" },
        { "Golden Library", "金色书库" },
        { "All That Glitters", "金光闪闪" },
        { "Three of a Kind", "三条" },
        { "House Money", "稳赚不赔" },
        { "Big Game Hunter", "王牌猎人" },
        { "No Orange Required", "无需橙卡" },
        { "Like the Wind", "疾风骤雨" },
        { "The Original Dozen", "原味十二胜" },
        { "Second Wind", "重振旗鼓" },
        { "Into the Deep", "深入地底" },
        { "Out of Reach", "遥不可及" },

        // ---- SoloStone-original static achievement summaries ----
        { "Win 100 eligible world matches.", "赢下100场有效对战。" },
        { "Win 10 eligible matches with each of the 11 classes.", "使用全部11个职业各赢下10场有效对战。" },
        { "Defeat 1,000 enemy minions.", "消灭1,000个敌方随从。" },
        { "Defeat 25 different named world NPCs.", "击败25名不同的电脑对手。" },
        { "Reach Legend for the first time.", "首次达到传说段位。" },
        { "Finish a ranked match at Legend 100 or better.", "在传说前100名内完成一场排名对战。" },
        { "Finish a ranked match at Legend 1.", "在传说第1名完成一场排名对战。" },
        { "Reach 3 wins in Regular Arena with three copies of the same card.", "在普通竞技模式中，携带3张相同卡牌达到3胜。" },
        { "Win a Regular Arena run.", "赢得一轮普通竞技模式。" },
        { "Finish a Regular Arena run at 5–0.", "以5–0战绩完成一轮普通竞技模式。" },
        { "Reach 7 wins in Classic Arena without drafting a Legendary.", "在经典竞技模式中未选任何传说卡牌并达到7胜。" },
        { "Win a Classic Arena run.", "赢得一轮经典竞技模式。" },
        { "Finish a Classic Arena run at 12–0.", "以12–0战绩完成一轮经典竞技模式。" },
        { "Win an Underground game with a card from a redraft in your deck.", "在地下竞技场中使用重选卡牌的套牌赢下一局。" },
        { "Win an Underground Arena run.", "赢得一轮地下竞技场。" },
        { "Finish an Underground Arena run at 12–0.", "以12–0战绩完成一轮地下竞技场。" },
        { "Win with exactly 1 Health and 0 Armor.", "以恰好1点生命值和0点护甲值获胜。" },
        { "Win with an empty deck and an empty hand.", "在牌库和手牌均为空时获胜。" },
        { "One spell destroys seven enemy minions.", "使用一张法术牌消灭7个敌方随从。" },
        { "A stolen enemy minion deals the lethal attack.", "用夺取的敌方随从攻击完成斩杀。" },
        { "Destroy both heroes at once for a natural draw.", "同时消灭双方英雄达成自然平局。" },
        { "Beat a Diamond/Legend NPC with only Free/Common cards.", "仅用免费和普通卡牌击败钻石/传说电脑对手。" },
        { "Start a turn at 1–5 Health against 25+ and win that turn.", "回合开始时生命值1–5且敌方25+，并于该回合获胜。" },
        { "Win with a hero attack after playing no minion cards.", "整局未打出随从牌并用英雄攻击完成斩杀。" },
        { "Win with one hit of 30+ overkill damage.", "单次造成30点以上溢出伤害并获胜。" },
        { "Counter an enemy spell costing 8+, then win.", "反制一张费用≥8点的敌方法术牌并获胜。" },
        { "Win from an empty board against 30+ Health in one turn.", "空场面对30+生命值的敌方英雄，单回合完成斩杀。" },
        { "Gain 50 Armor and win with 25+ Armor left.", "累计获得50点护甲值并在获胜时保留25点以上护甲值。" },
        { "Beat a Diamond/Legend NPC without losing Health.", "不损失任何生命值击败钻石/传说电脑对手。" },
        { "Control six minions of six different types, then win.", "同时控制6个不同类型的随从并获胜。" },
        { "Control seven different minions of one type, then win.", "同时控制7个同类型但不同名的随从并获胜。" },
        { "Topdeck a spell into an empty hand and deal lethal with it.", "空手牌时神抽法术牌并立即用其完成斩杀。" },
        { "Control three stolen enemy minions at once, then win.", "同时控制3个夺取的敌方随从并获胜。" },
        { "Beat a Diamond/Legend NPC before your fifth turn.", "在第5回合开始前击败钻石/传说电脑对手。" },
        { "Take 10 fatigue damage and win.", "受到10点疲劳伤害并获胜。" },
        { "Summon 15 minions in one turn, then win.", "单回合召唤15个随从并获胜。" },
        { "Destroy seven of your own minions in one turn, then win.", "单回合用己方效果消灭7个己方随从并获胜。" },
        { "Freeze five enemy minions with one spell and win that turn.", "用一张法术牌冻结5个敌方随从并在该回合获胜。" },
        { "Trigger eight Deathrattles in one turn, then win.", "单回合触发8次亡语并获胜。" },
        { "Deal 20 Hero Power damage to the enemy hero, then win.", "用英雄技能对敌方英雄造成20点伤害并获胜。" },
        { "A 1-Attack minion deals exact lethal.", "用1点攻击力的随从完成精准斩杀。" },
        { "A Reborn minion survives a turn, then attacks for lethal.", "复生随从存活一回合后攻击完成斩杀。" },
        { "Burn three enemy cards in one turn, then win.", "单回合爆掉对手3张牌并获胜。" },
        { "Win during an extra turn.", "在额外回合中获胜。" },
        { "A spell taken from the opponent deals lethal.", "用从对手处获得的法术牌完成斩杀。" },
        { "Spend 30 Corpses in one match, then win.", "单局消耗30份尸体并获胜。" },
        { "Attack with your hero on five turns and deal lethal.", "英雄在5个不同回合攻击并完成斩杀。" },
        { "Reach 10 Mana while the enemy has 5 or less, then win.", "在对手不超过5个法力水晶时达到10个法力水晶并获胜。" },
        { "A starting-deck Beast deals lethal with 20+ Attack.", "初始套牌中的野兽以20+攻击力完成斩杀。" },
        { "Cast ten spells in one turn and win that turn.", "单回合施放10个法术并在该回合获胜。" },
        { "A Silver Hand Recruit deals lethal with 15+ Attack.", "白银之手新兵以15+攻击力完成斩杀。" },
        { "Drop to 5 Health, heal 25, win at full Health.", "降至5点及以下生命值后回复25点生命值并满血获胜。" },
        { "Activate four Combos in one turn, then win.", "单回合触发4次连击并获胜。" },
        { "Control seven Totems including all four basics, then win.", "同时控制7个图腾（含全部4个基础图腾）并获胜。" },
        { "Take 30 self-damage, then win at 10+ Health.", "受到30点自残伤害后以10点以上生命值获胜。" },
        { "An awakened Petrified Ogre deals the winning attack.", "用苏醒的石化食人魔完成制胜攻击。" },
        { "Beat a Diamond/Legend NPC with a singleton deck.", "使用宇宙（无重复）套牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with only minion cards.", "仅携带随从牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with no minion cards.", "不携带任何随从牌击败钻石/传说电脑对手。" },
        { "Beat a Legend NPC with no Legendary cards.", "不携带任何传说卡牌击败传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with no Neutral cards.", "不携带任何中立卡牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with only Neutral cards.", "仅携带中立卡牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with only 0–3 Cost cards.", "仅携带费用0–3点的卡牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with 15+ cards costing 7+.", "携带15张以上费用≥7点的卡牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with a one-expansion deck.", "使用单一扩展包套牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with two cards at each Cost 1–7.", "在1–7费每个费用至少携带2张牌击败钻石/传说电脑对手。" },
        { "Beat a Diamond/Legend NPC with ten cards you crafted.", "携带10张亲手制作的卡牌击败钻石/传说电脑对手。" },
        { "Play 250 different collectible cards.", "打出250张不同的可收集卡牌。" },
        { "Own a full playable set of one expansion.", "集齐一个扩展包的全部可收集卡牌。" },
        { "Unlock your first Signature through card mastery.", "通过卡牌精通解锁第一张异画卡牌。" },
        { "Unlock your first Signature card through card mastery.", "通过卡牌精通解锁你的第一张异画卡牌。" },
        { "Unlock your first Diamond through card mastery.", "通过卡牌精通解锁第一张钻石卡牌。" },
        { "Unlock your first Diamond card through card mastery.", "通过卡牌精通解锁你的第一张钻石卡牌。" },
        { "Unlock 50 Golden cards through card mastery.", "通过卡牌精通解锁50张金色卡牌。" },
        { "Win with a personal deck containing only premium cards.", "使用全部为高级外观牌的个人套牌获胜。" },

        // ---- Run achievement titles ----
        { "Dungeon Run: All Classes", "地下城冒险：全职业通关" },
        { "Dungeon Run: All Final Bosses", "地下城冒险：全部最终首领" },
        { "Dungeon Run: Second Chance", "地下城冒险：再来一次" },
        { "Dungeon Run: Back for More", "地下城冒险：百折不挠" },
        { "Monster Hunt: All Hunters", "怪物狩猎：全猎人通关" },
        { "Monster Hunt: Hagatha the Witch", "怪物狩猎：女巫哈加莎" },
        { "Monster Hunt: Second Chance", "怪物狩猎：再来一次" },
        { "Monster Hunt: Back for More", "怪物狩猎：百折不挠" },
        { "Solo Brawls: The League of Explorers: Revived!", "单人乱斗：探险者协会：重返战场" },
        { "Solo Brawls: Blackrock Crash", "单人乱斗：黑石山大冲撞" },
        { "Blackrock Crash: Supreme Archaeologist", "黑石山大冲撞：至高考古学家" },
        { "Blackrock Crash: Speed Run", "黑石山大冲撞：速通达人" },
        { "Blackrock Crash: Lightning Run", "黑石山大冲撞：极速传说" },
        { "Solo Brawls: Second Chance", "单人乱斗：再来一次" },
        { "Solo Brawls: Back for More", "单人乱斗：百折不挠" },
        { "Dalaran Heist: Mastermind", "达拉然大劫案：幕后主谋" },
        { "Dalaran Heist: League of E.V.I.L.", "达拉然大劫案：怪盗军团" },
        { "Dalaran Heist: Heroic Heist", "达拉然大劫案：英雄难度" },
        { "Dalaran Heist: Grand Heist", "达拉然大劫案：英雄全通" },
        { "Dalaran Heist: Second Chance", "达拉然大劫案：再来一次" },
        { "Dalaran Heist: Repeat Offender", "达拉然大劫案：故技重施" },
        { "Tombs of Terror: Saviors of Uldum", "古墓惊魂：奥丹姆奇兵" },
        { "Tombs of Terror: Full Expedition", "古墓惊魂：全员探险" },
        { "Tombs of Terror: Heroic Delver", "古墓惊魂：英雄探索者" },
        { "Tombs of Terror: Heroic Sanctum", "古墓惊魂：英雄圣殿" },
        { "Tombs of Terror: Heroic Saviors", "古墓惊魂：英雄全通" },
        { "Tombs of Terror: Second Chance", "古墓惊魂：再来一次" },
        { "Tombs of Terror: Veteran Explorer", "古墓惊魂：资深探险家" },
        { "Couch Co-op: Nefarian Rises!", "本地双人合作：奈法利安的崛起！" },

        // ---- Run achievement conditions ----
        { "Clear Dungeon Run with all nine classes.", "使用全部九个职业通关地下城冒险。" },
        { "Defeat all five Dungeon Run final bosses across your clears.", "在多次通关中击败地下城冒险的全部五个最终首领。" },
        { "Clear Dungeon Run after tying a boss fight in that run.", "在一轮地下城冒险中曾与首领战平后成功通关。" },
        { "Clear Dungeon Run three times with the same class.", "使用同一职业通关地下城冒险三次。" },
        { "Clear Monster Hunt with all four hunters.", "使用全部四位猎人通关怪物狩猎。" },
        { "Defeat Hagatha in the Final Challenge.", "在最终挑战中击败哈加莎。" },
        { "Clear Monster Hunt after tying a boss fight in that run.", "在一轮怪物狩猎中曾与首领战平后成功通关。" },
        { "Clear Monster Hunt three times with the same hunter.", "使用同一猎人通关怪物狩猎三次。" },
        { "Clear The League of Explorers: Revived!", "通关「探险者协会：重返战场」！"},
        { "Clear Blackrock Crash.", "通关「黑石山大冲撞」。" },
        { "Clear Blackrock Crash as Rafaam.", "使用拉法姆通关「黑石山大冲撞」。" },
        { "Clear Blackrock Crash in 60 minutes or less.", "在60分钟内通关「黑石山大冲撞」。" },
        { "Clear Blackrock Crash in 40 minutes or less.", "在40分钟内通关「黑石山大冲撞」。" },
        { "Clear a Solo Brawl run after tying a boss fight in that run.", "在一轮单人乱斗中曾与首领战平后成功通关。" },
        { "Clear the same Solo Brawl run three times.", "连续或累计通关同一单人乱斗三次。" },
        { "Clear Chapter 1: Dalaran Bank.", "通关第一章：达拉然银行。" },
        { "Clear Chapter 2: The Violet Hold.", "通关第二章：紫罗兰监狱。" },
        { "Clear Chapter 3: Streets of Dalaran.", "通关第三章：达拉然街道。" },
        { "Clear Chapter 4: The Underbelly.", "通关第四章：下水道。" },
        { "Defeat Archmage Khadgar and clear Kirin Tor Citadel.", "击败大法师卡德加并通关肯瑞托城堡。" },
        { "Clear all five chapters of The Dalaran Heist.", "通关达拉然大劫案的全部五个章节。" },
        { "Clear a Dalaran Heist chapter with all nine heroes.", "使用全部九位英雄各通关一个达拉然大劫案章节。" },
        { "Clear any chapter of The Dalaran Heist on Heroic difficulty.", "在英雄难度下通关达拉然大劫案的任意章节。" },
        { "Clear all five chapters of The Dalaran Heist on Heroic difficulty.", "在英雄难度下通关达拉然大劫案的全部五个章节。" },
        { "Clear a Dalaran Heist chapter after tying a boss fight in that run.", "在一轮达拉然大劫案中曾与首领战平后通关该章节。" },
        { "Clear three Dalaran Heist chapters with the same hero.", "使用同一英雄通关三个达拉然大劫案章节。" },
        { "Defeat Vesh, Plague Lord of Murlocs in The Lost City.", "在失落之城击败维希，鱼人灾祸领主。" },
        { "Defeat K'zrath, Plague Lord of Madness in Scorching Dunes.", "在灼热沙丘击败凯兹莱斯，疯狂灾祸领主。" },
        { "Defeat Xatma, Plague Lord of Death in Tomb of the Watcher.", "在观察者之墓击败扎特玛，死亡灾祸领主。" },
        { "Defeat Icarax, Plague Lord of Wrath in Halls of Origination.", "在起源大厅击败伊卡拉斯，愤怒灾祸领主。" },
        { "Defeat Tekahn, Plague Lord of Flame in Sanctum of the Sun.", "在太阳圣殿击败塔卡恒，火焰灾祸领主。" },
        { "Clear all five chapters of Tombs of Terror.", "通关古墓惊魂的全部五个章节。" },
        { "Clear a Tombs of Terror chapter with all four Explorers.", "使用全部四位探险者各通关一个古墓惊魂章节。" },
        { "Clear any chapter of Tombs of Terror on Heroic difficulty.", "在英雄难度下通关古墓惊魂的任意章节。" },
        { "Defeat Tekahn, Plague Lord of Flame on Heroic difficulty.", "在英雄难度下击败塔卡恒，火焰灾祸领主。" },
        { "Clear all five chapters of Tombs of Terror on Heroic difficulty.", "在英雄难度下通关古墓惊魂的全部五个章节。" },
        { "Clear a Tombs of Terror chapter after tying a boss fight in that run.", "在一轮古墓惊魂中曾与首领战平后通关该章节。" },
        { "Clear three Tombs of Terror chapters with the same Explorer.", "使用同一探险者通关三个古墓惊魂章节。" },
        { "Defeat Nefarian together in Nefarian Rises!", "在「奈法利安的崛起！」中合作击败奈法利安！" },

        // ---- Long inspection conditions ----
        { "Win with exactly 1 Health and 0 Armor after the final resolution.", "最终结算后以恰好1点生命值和0点护甲值获胜。" },
        { "Win while both your deck and hand contain 0 cards after the final resolution.", "最终结算后在牌库和手牌均为空时获胜。" },
        { "One spell you play destroys all seven enemy minions that were on board when it began resolving; none may leave through bounce, transform, control change, or silence-only removal.", "你施放的一张法术牌消灭了开始结算时场上的全部7个敌方随从（不得通过移回手牌、变形、控制权变更或沉默移除离场）。" },
        { "A minion that first entered play under opposing control, then changed to your control, attacks and deals direct lethal to the opposing hero. It must be that same entity, not a generated copy.", "一个最初在对手控制下进场、随后转入你控制的随从通过攻击直接斩杀敌方英雄（必须是同一随从，而非衍生复制）。" },
        { "A single resolution destroys both heroes and ends the match in a natural draw. Turn-limit draws do not count.", "同一次结算消灭双方英雄并达成自然平局。回合上限平局不计入。" },
        { "Defeat a queued Diamond/Legend world NPC with a legal personal deck and sideboards containing only Free/Common cards.", "使用仅包含免费/普通卡牌的合法个人套牌（含附加牌）击败钻石/传说电脑对手。" },
        { "Begin your turn at 1–5 Health and 0 Armor against an enemy at 25+ Health, then win during that turn.", "回合开始时生命值1–5且护甲值为0，敌方生命值25+，并于该回合获胜。" },
        { "Deal lethal with your hero’s attack in a match where you played no minion cards. Summons from non-minion cards are allowed.", "在整局未打出随从牌的对战中，用英雄攻击完成斩杀（允许非随从牌召唤的随从）。" },
        { "Win with a single damage event dealing at least 30 damage beyond the enemy hero’s remaining Health plus Armor. Prevented damage and destruction effects do not count.", "单次伤害事件超出敌方英雄剩余生命值与护甲值之和至少30点并获胜（被防止的伤害和消灭效果不计入）。" },
        { "Spend at least 30 Corpses in one match, then win.", "单局消耗至少30份尸体并获胜。" },
        { "Your hero attacks on five different turns and delivers the final lethal attack.", "你的英雄在5个不同回合发动攻击并完成最终斩杀。" },
        { "Reach at least 10 maximum Mana while the opponent has no more than 5 maximum Mana, then win. Temporary spendable Mana does not count.", "在对手最大法力值不超过5点时达到至少10点最大法力值并获胜（临时法力值不计入）。" },
        { "A Beast from your starting deck survives an opposing turn on your board, then delivers lethal with at least 20 Attack.", "你初始套牌中的一只野兽在你的场上存活过一个对手回合，随后以至少20点攻击力完成斩杀。" },
        { "Cast ten spells in one turn, then win during that turn. Automatic recasts and effects that cast cards for you do not count as your plays.", "单回合施放10个法术并于该回合获胜（自动重放及由其他效果施放的法术不计入）。" },
        { "A Silver Hand Recruit delivers lethal with at least 15 Attack. It must still be a Recruit, not a transformed minion.", "一个白银之手新兵以至少15点攻击力完成斩杀（须仍为新兵，而非变形后的随从）。" },
        { "Fall to 5 or less Health, subsequently restore at least 25 actual Health to your hero, and win at full Health. Armor and overhealing do not count.", "生命值降至5点或以下，随后为英雄实际回复至少25点生命值并满血获胜（护甲与过量治疗不计入）。" },
        { "Play and activate four Combo cards in one turn, then win. Unactivated Combo text does not count.", "单回合打出并触发4张连击牌的连击效果，然后获胜。" },
        { "Control seven Totems at once, including each of the four basic Hero Power Totems, then win.", "同时控制7个图腾，其中包括全部4个基础英雄技能图腾，然后获胜。" },
        { "Take at least 30 actual damage to your hero from your own cards or Hero Power during a match, then win at 10+ Health. Health payments are not damage.", "单局中因己方卡牌或英雄技能使英雄实际受到至少30点伤害，然后以10+生命值获胜（支付生命值不计为伤害）。" },
        { "A Petrified Ogre from your starting deck awakens, survives a complete opposing turn while awake on your board, then delivers the match-winning lethal attack.", "初始套牌中的石化食人魔苏醒，在清醒状态下存活过一个完整的对手回合，随后完成制胜斩杀攻击。" },
        { "Defeat a queued Diamond/Legend world NPC with no repeated base card identity anywhere in your starting main deck or sideboards. Cosmetic versions and equivalent reprints are the same identity.", "使用初始主套牌及附加牌中无重复基础卡牌的套牌击败钻石/传说电脑对手（不同外观与重印视为同一张牌）。" },
        { "Defeat a queued Diamond/Legend world NPC with a legal personal starting deck and sideboards containing only minion cards.", "使用仅含随从牌的合法个人套牌（含附加牌）击败钻石/传说电脑对手。" },
        { "Defeat a queued Diamond/Legend world NPC with no minion cards in your personal starting deck or sideboards. Summons from other card types are allowed.", "使用不含随从牌的个人套牌（含附加牌）击败钻石/传说电脑对手（允许其他牌召唤随从）。" },
        { "Beat a queued Legend world NPC with no Legendary cards in your personal starting deck or sideboards.", "使用不含传说卡牌的个人套牌（含附加牌）击败传说电脑对手。" },
        { "Defeat a queued Diamond/Legend world NPC with no Neutral cards in your personal starting deck or sideboards.", "使用不含中立卡牌的个人套牌（含附加牌）击败钻石/传说电脑对手。" },
        { "Defeat a queued Diamond/Legend world NPC with only Neutral cards in your personal starting deck and sideboards. Your hero and starting Hero Power are exempt.", "使用仅含中立卡牌的个人套牌（含附加牌）击败钻石/传说电脑对手（英雄与初始英雄技能除外）。" },
        { "Defeat a queued Diamond/Legend world NPC with every card in your personal starting deck and sideboards costing at most 3 at base cost.", "使用所有卡牌（含附加牌）基础法力值消耗不超过3点的个人套牌击败钻石/传说电脑对手。" },
        { "Defeat a queued Diamond/Legend world NPC with at least 15 cards in your starting main deck costing 7+ at base cost.", "使用初始主套牌中至少有15张基础法力值消耗≥7点的个人套牌击败钻石/传说电脑对手。" },
        { "Defeat a queued Diamond/Legend world NPC with at least 20 main-deck cards from one expansion; every other main-deck/sideboard card must be from that same expansion or Core.", "使用至少20张主套牌来自同一扩展包（其余主套牌/附加牌仅来自该扩展包或核心）击败钻石/传说电脑对手。" },
        { "Defeat a queued Diamond/Legend world NPC with at least two starting main-deck cards at each base Mana cost from 1 through 7.", "使用在基础法力值消耗1至7点每一档至少各有2张主套牌的套牌击败钻石/传说电脑对手。" },
        { "Counter an opposing spell with a base cost of at least 8, then win. Redirecting, preventing damage, or removing its target does not count as countering it.", "反制一张基础费用≥8点的敌方法术牌并获胜（转移目标、防止伤害或消灭目标不计为反制）。" },
        { "Begin your turn with no friendly minions and an opposing hero at 30+ Health plus Armor, then win during that turn.", "回合开始时己方无随从且敌方英雄生命值与护甲值之和≥30，并于该回合获胜。" },
        { "Gain 50 Armor in a match and win with at least 25 Armor remaining.", "单局获得50点护甲值并在获胜时保留至少25点护甲值。" },
        { "Win without your hero ever losing Health after the match began, against a Diamond/Legend NPC. Armor loss is allowed; player Health costs invalidate it.", "在对战钻石/传说电脑对手时全程未损失生命值并获胜（允许损失护甲，但支付生命值会使条件失效）。" },
        { "Simultaneously control at least six minions that can represent six different minion types, then win. Each minion supplies at most one distinct type, including dual-type/All minions.", "同时控制至少6个可代表6种不同随从类型的随从并获胜（每个随从至多提供1种类型）。" },
        { "Simultaneously control seven minions with different base card identities sharing one minion type, then win. Seven identical tokens do not count.", "同时控制7个基础卡牌不同但共享同一随从类型的随从并获胜（7个相同衍生随从不计入）。" },
        { "Begin your turn with an empty hand; the normal turn-start draw is a spell you immediately play as your first action, and that spell deals direct lethal. No additional draws or intervening player actions.", "回合开始时为空手牌，正常抽到的法术牌作为第一个操作立即打出并直接斩杀。" },
        { "Simultaneously control three minion entities that first entered play under opposing control and subsequently changed to your control, then win. Generated copies do not count.", "同时控制3个最初在对手控制下进场、后转入你控制的随从并获胜（衍生复制不计入）。" },
        { "Win before your fifth turn begins against a queued Diamond/Legend NPC. A genuine lethal or NPC concession qualifies; the normal short-match currency rule stays independent.", "在对战钻石/传说电脑对手时，在第5回合开始前获胜（正常斩杀或对手认输均可）。" },
        { "Take at least 10 actual fatigue damage to your hero during a match and win. Prevented damage and damage absorbed entirely by Armor do not count.", "单局中英雄实际受到至少10点疲劳伤害并获胜（被防止或全部被护甲吸收的伤害不计入）。" },
        { "Summon 15 friendly minions in one turn, then win. Each entry into play counts, including resummons; transform and control change do not.", "单回合召唤15个友方随从并获胜（含重新召唤，不含变形和控制权变更）。" },
        { "Your own effects destroy at least seven friendly minions during one turn, then you win. Combat deaths from attacking and enemy-caused deaths do not count.", "单回合用己方效果消灭至少7个友方随从并获胜（战斗死亡及敌方造成的死亡不计入）。" },
        { "One spell you play Freezes at least five enemy minions that were not already Frozen, then you win during that turn.", "施放一张法术牌冻结至少5个此前未被冻结的敌方随从，并于该回合获胜。" },
        { "Resolve eight friendly Deathrattles from at least four different minion entities in one turn, then win. Each Deathrattle activation counts once; suppressed Deathrattles do not count.", "单回合从至少4个不同友方随从身上触发8次亡语并获胜。" },
        { "Deal at least 20 damage to the opposing hero with your Hero Power during a match, then win. Hero attacks, spawned minions, and delayed independent enchantments do not count.", "单局中使用英雄技能对敌方英雄造成至少20点伤害并获胜。" },
        { "An attacking minion with exactly 1 Attack deals exact lethal to the opposing hero. Triggered damage or another effect finishing the opponent does not qualify.", "攻击力恰好为1的攻击随从对敌方英雄造成精准斩杀。" },
        { "A friendly minion that returned via Reborn survives the following opposing turn, then delivers a lethal attack. A different copy, resurrection, or transformation does not count.", "通过复生返场的友方随从存活过随后的对手回合，再发动攻击完成斩杀。" },
        { "Your card effects cause the opponent to attempt at least three draws into a full hand in one turn, burning those cards, then you win. Enemy-initiated draws do not count.", "己方卡牌效果使对手在单回合内因手牌已满至少爆掉3张牌，随后获胜。" },
        { "Win during an actual extra turn granted to you by a card effect. Ordinary skipped opponent actions or an opponent concession before the extra turn starts do not count.", "在卡牌效果赋予的额外回合中获胜。" },
        { "A spell that previously belonged to the opposing hand or deck and was actually transferred to you deals direct lethal. Created copies and stolen-minion attacks do not qualify.", "一张原本属于对手手牌或牌库、后被转移至你手中的法术牌直接造成斩杀。" },
        { "Win 100 eligible world matches over your career. Losses never reset progress.", "累计赢下100场有效对战。失败不会重置进度。" },
        { "Win ten eligible world matches with each of the eleven starting hero classes. Later hero transformations do not change class credit.", "使用全部11个初始职业各赢下10场有效对战（对局中变身不改变职业归属）。" },
        { "Play 250 different collectible base card identities across eligible matches. Equivalent reprints and premium versions count once; tokens and automatic casts do not count.", "在有效对战中打出250张不同的可收集基础卡牌（重印与不同外观仅计一次）。" },
        { "Defeat 1,000 enemy minions across eligible matches. Credit only deaths caused by your attacks/effects; one death occurrence counts once, and revived minions can die again. Enemy sacrifices, hand burns, bounces, and control changes do not count.", "在有效对战中由你的攻击或效果消灭1,000个敌方随从。" },
        { "Own a playable set of every collectible card in one supported non-Core expansion. Combine owned premium/normal copies up to each card’s playable limit; exclude tokens and temporarily loaned cards.", "集齐一个非核心扩展包的全部可收集卡牌（普通与高级外观合计计算至携带上限，不含衍生牌和临时借用牌）。" },
        { "Defeat 25 different named world NPC identities. Names changing and rematches do not add distinct opponents.", "击败25名不同的电脑对手。" },
        { "Beat a queued Diamond/Legend NPC using a personal deck containing at least ten different card identities you previously crafted and still own. The deck must use those identities; copying an imported recipe does not bypass ownership checks.", "使用包含至少10张亲手制作并仍拥有的不同卡牌的个人套牌击败钻石/传说电脑对手。" },
        { "Finish a settled ranked match at Legend rank 100 or better for the first time.", "首次在已结算的排名对战中达到传说前100名。" },
        { "Finish a settled ranked match at Legend rank 1 for the first time.", "首次在已结算的排名对战中达到传说第1名。" },
        { "Win an eligible match of at least four turns with a personal deck whose every card is premium.", "使用全部由高级外观牌组成的个人套牌，完成至少4回合并赢得一场有效对战。" },
    };

    internal static string Translate(string input, Func<string, string> fallback)
    {
        if (string.IsNullOrEmpty(input)) return input;
        if (Exact.TryGetValue(input, out string zh)) return zh;

        // "NEW  <name>"
        if (input.StartsWith("NEW  ", StringComparison.Ordinal))
            return "新  " + Translate(input.Substring(5), fallback);

        // "Level <n>"
        if (input.StartsWith("Level ", StringComparison.Ordinal) && int.TryParse(input.Substring(6), out _))
            return "等级 " + input.Substring(6);

        // "<n> Feats points" / "+<n> Feats points" (single-line or FeatReveal multi-line)
        var m = Regex.Match(input, @"^(\+?)([\d,]+) Feats points$");
        if (m.Success) return m.Groups[1].Value + m.Groups[2].Value + "点事迹名望";
        if (input.StartsWith("+", StringComparison.Ordinal) && input.Contains(" Feats points\n"))
        {
            string[] parts = input.Split(new[] { '\n' }, 2);
            return Translate(parts[0], fallback) + "\n" + TranslateRewardList(parts[1], fallback);
        }

        // Category - Subcategory heading ("GLOBAL_PROGRESSION_ACHIEVEMENT_SUBCATEGORY_NAME")
        int dash = input.IndexOf(" - ", StringComparison.Ordinal);
        if (dash > 0 && input.IndexOf(" - ", dash + 3, StringComparison.Ordinal) < 0)
        {
            string left = input.Substring(0, dash), right = input.Substring(dash + 3);
            if (Exact.TryGetValue(left, out string zl) && Exact.TryGetValue(right, out string zr))
                return zl + " - " + zr;
        }

        // Standalone reward list (Card back: ..., Hero skin: ..., Linked milestone: ..., "100 gold, 1 ... pack")
        if (input.StartsWith("Card back: ", StringComparison.Ordinal)
            || input.StartsWith("Hero skin: ", StringComparison.Ordinal)
            || input.StartsWith("Linked milestone: ", StringComparison.Ordinal)
            || Regex.IsMatch(input, @"^[\d,]+ (gold|dust|.+ packs?)(, |$)", RegexOptions.IgnoreCase))
        {
            string translatedReward = TranslateRewardList(input, fallback);
            if (translatedReward != input) return translatedReward;
        }

        // "<n> dust" / "<n> gold"
        m = Regex.Match(input, @"^([\d,]+) dust$");
        if (m.Success) return m.Groups[1].Value + " 奥术之尘";
        m = Regex.Match(input, @"^([\d,]+) gold$");
        if (m.Success) return m.Groups[1].Value + " 金币";

        // Dynamic run feat titles / conditions
        m = Regex.Match(input, @"^(Dungeon Run|Monster Hunt|Dalaran Heist|Tombs of Terror): (.+)$");
        if (m.Success)
            return Translate(m.Groups[1].Value, fallback) + "：" + fallback(m.Groups[2].Value);

        m = Regex.Match(input, @"^Clear Dungeon Run as (.+)\.$");
        if (m.Success) return "使用" + fallback(m.Groups[1].Value) + "通关地下城冒险。";
        m = Regex.Match(input, @"^Defeat (.+) as the final boss of Dungeon Run\.$");
        if (m.Success) return "击败地下城冒险的最终首领" + fallback(m.Groups[1].Value) + "。";
        m = Regex.Match(input, @"^Clear Monster Hunt as (.+)\.$");
        if (m.Success) return "使用" + fallback(m.Groups[1].Value) + "通关怪物狩猎。";
        m = Regex.Match(input, @"^Clear any chapter of The Dalaran Heist as (.+)\.$");
        if (m.Success) return "使用" + fallback(m.Groups[1].Value) + "通关达拉然大劫案的任意章节。";
        m = Regex.Match(input, @"^Clear any Tombs of Terror chapter as (.+)\.$");
        if (m.Success) return "使用" + fallback(m.Groups[1].Value) + "通关古墓惊魂的任意章节。";

        // Track conditions & rewards
        m = Regex.Match(input, @"^Reach combined class level (\d+)\.$");
        if (m.Success) return "职业总等级达到" + m.Groups[1].Value + "级。";
        m = Regex.Match(input, @"^Reach (.+) level (\d+)\.$");
        if (m.Success) return fallback(m.Groups[1].Value) + "达到" + m.Groups[2].Value + "级。";
        m = Regex.Match(input, @"^Win Ranked matches as (.+)\.$");
        if (m.Success) return "使用" + fallback(m.Groups[1].Value) + "赢得排名对战。";
        m = Regex.Match(input, @"^(Golden|Honored) (.+) portrait$");
        if (m.Success) return (m.Groups[1].Value == "Golden" ? "金色" : "荣誉") + fallback(m.Groups[2].Value) + "头像";
        m = Regex.Match(input, @"^(.+) — (Golden|Diamond|Signature)$");
        if (m.Success)
        {
            string tier = m.Groups[2].Value == "Golden" ? "金色" : m.Groups[2].Value == "Diamond" ? "钻石" : "异画";
            return m.Groups[1].Value + " — " + tier;
        }
        m = Regex.Match(input, @"^(\d+) / (\d+) wins$");
        if (m.Success) return m.Groups[1].Value + " / " + m.Groups[2].Value + " 胜";

        // Inspection popup lines (Progress / Reward / Eligibility)
        if (input.Contains("\nReward: ") || input.StartsWith("Progress: ", StringComparison.Ordinal) || input.StartsWith("Reward: ", StringComparison.Ordinal))
        {
            string[] lines = input.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.StartsWith("Progress: ", StringComparison.Ordinal))
                    lines[i] = "进度：" + line.Substring(10).Replace(" wins", " 胜");
                else if (line.StartsWith("Reward: ", StringComparison.Ordinal))
                    lines[i] = "奖励：" + TranslateRewardList(line.Substring(8), fallback);
                else
                    lines[i] = Translate(line, fallback);
            }
            return string.Join("\n", lines);
        }

        // Cosmetic preview hint fallback (LocalAchievementCosmeticCopy)
        m = Regex.Match(input, @"^完成“(.+)”后获得。\n打开“(.+)”查看达成条件。$", RegexOptions.Singleline);
        if (m.Success)
            return "完成“" + Translate(m.Groups[1].Value, fallback) + "”后获得。\n打开“" + m.Groups[2].Value + "”查看达成条件。";

        return null;
    }

    internal static string TranslateRewardList(string raw, Func<string, string> fallback)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        if (Exact.TryGetValue(raw, out string direct)) return direct;
        string[] parts = raw.Split(new[] { ", " }, StringSplitOptions.None);
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (Exact.TryGetValue(p, out string zh)) { parts[i] = zh; continue; }
            var m = Regex.Match(p, @"^([\d,]+) gold$");
            if (m.Success) { parts[i] = m.Groups[1].Value + " 金币"; continue; }
            m = Regex.Match(p, @"^([\d,]+) dust$");
            if (m.Success) { parts[i] = m.Groups[1].Value + " 奥术之尘"; continue; }
            m = Regex.Match(p, @"^(\d+) Standard packs?$");
            if (m.Success) { parts[i] = m.Groups[1].Value + " 包标准卡牌包"; continue; }
            m = Regex.Match(p, @"^(\d+) (.+) packs?$");
            if (m.Success) { parts[i] = m.Groups[1].Value + " 包" + fallback(m.Groups[2].Value) + "卡牌包"; continue; }
            if (p.StartsWith("Card back: ", StringComparison.Ordinal)) { parts[i] = "卡背图案：" + Translate(p.Substring(11), fallback); continue; }
            if (p.StartsWith("Hero skin: ", StringComparison.Ordinal)) { parts[i] = "英雄皮肤：" + Translate(p.Substring(11), fallback); continue; }
            if (p.StartsWith("Linked milestone: ", StringComparison.Ordinal)) { parts[i] = "天梯里程碑：" + fallback(p.Substring(18)); continue; }
            if (p.StartsWith("Golden ", StringComparison.Ordinal)) { parts[i] = "金色" + p.Substring(7); continue; }
            if (p.StartsWith("Diamond ", StringComparison.Ordinal)) { parts[i] = "钻石" + p.Substring(8); continue; }
            if (p.StartsWith("Signature ", StringComparison.Ordinal)) { parts[i] = "异画" + p.Substring(10); continue; }
        }
        return string.Join("，", parts);
    }
}
