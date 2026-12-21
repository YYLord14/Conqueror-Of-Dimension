using System;
using System.Collections.Generic;
using UnityEngine;

namespace ConquerorOfDimension
{
    public enum GameLanguage
    {
        English = 0,
        Turkish = 1,
        Spanish = 2,
        Portuguese = 3,
        Korean = 4,
        Japanese = 5
    }

    public static class L
    {
        private const string PrefKey = "COD_Language";
        private static bool loaded = false;
        private static GameLanguage current = GameLanguage.English;

        public static event Action<GameLanguage> OnLanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    int saved = PlayerPrefs.GetInt(PrefKey, (int)GameLanguage.English);
                    current = (saved >= 0 && saved <= 5) ? (GameLanguage)saved : GameLanguage.English;
                }
                return current;
            }
        }

        public static bool IsTurkish => CurrentLanguage == GameLanguage.Turkish;

        public static void SetLanguage(GameLanguage lang)
        {
            loaded = true;
            if (current == lang) return;
            current = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(current);
        }

        public static string T(string en, string tr)
        {
            switch (CurrentLanguage)
            {
                case GameLanguage.Turkish: return tr;
                case GameLanguage.Spanish: return Lookup(EsPhrases, en);
                case GameLanguage.Portuguese: return Lookup(PtPhrases, en);
                case GameLanguage.Korean: return Lookup(KoPhrases, en);
                case GameLanguage.Japanese: return Lookup(JaPhrases, en);
                default: return en;
            }
        }

        private static string Lookup(Dictionary<string, string> dict, string en)
        {
            if (string.IsNullOrEmpty(en)) return en;
            if (dict.TryGetValue(en, out string val)) return val;
            return en;
        }

        private static readonly Dictionary<string, string> EsPhrases = new Dictionary<string, string>
        {
            // Main Menu & Lobby
            { "Turn-Based Online Strategy on Graph Paper", "Estrategia por turnos en papel cuadriculado" },
            { "Commander Name...", "Nombre del comandante..." },
            { "Create New Room", "Crear nueva sala" },
            { "Join Room", "Unirse a sala" },
            { "Settings", "Ajustes" },
            { "About", "Acerca de" },
            { "Exit", "Salir" },
            { "CREATE NEW ROOM", "CREAR NUEVA SALA" },
            { "JOIN ROOM", "UNIRSE A SALA" },
            { "ROOM LOBBY", "SALA DE ESPERA" },
            { "SETTINGS", "AJUSTES" },
            { "Back", "Atrás" },
            { "Offline / Solo Test", "Prueba sin conexión" },
            { "Create Online Room", "Crear sala online" },
            { "Join Online Room", "Unirse a sala online" },
            { "Copy Code", "Copiar código" },
            { "Leave Room", "Salir de la sala" },
            { "Start Match", "Iniciar partida" },
            { "Waiting for Host...", "Esperando al anfitrión..." },
            { "Players", "Jugadores" },
            { "Alliance Mode", "Modo de alianza" },
            { "Allow Betrayal", "Permitir traición" },
            { "Day 1 Duration", "Duración Día 1" },
            { "Other Days", "Otros días" },
            { "Draft Regions / Player", "Regiones / Jugador" },
            { "SELECT MAP", "SELECCIONAR MAPA" },
            { "Music Volume", "Volumen de música" },
            { "Mute", "Silenciar" },
            { "Unmute", "Activar sonido" },
            { "Language:", "Idioma:" },

            // HUD & Categories
            { "Economy", "Economía" },
            { "Social", "Social" },
            { "Political", "Política" },
            { "Military", "Militar" },
            { "Diplomacy", "Diplomacia" },
            { "History", "Historial" },
            { "COMMAND MENU", "MENÚ DE MANDO" },
            { "Ready / End Day", "Listo / Fin del día" },
            { "Ready!", "¡Listo!" },
            { "Auto Draft", "Draft Auto" },
            { "Auto Place", "Colocar Auto" },

            // Resources & Subtabs
            { "Wood", "Madera" },
            { "Food", "Comida" },
            { "Stone", "Piedra" },
            { "Iron", "Hierro" },
            { "Gold", "Oro" },
            { "Units", "Unidades" },
            { "Barracks", "Cuarteles" },
            { "Navy", "Armada" },
            { "Defense", "Defensa" },
            { "March", "Campaña" },
            { "Treaties", "Tratados" },
            { "Trade", "Comercio" },
            { "Ceasefire", "Alto el fuego" },
            { "Alliance", "Alianza" },
            { "Military Access", "Paso militar" },
            { "Trade Agreement", "Acuerdo comercial" },
            { "Declare War", "Declarar guerra" },
            { "Support", "Apoyo" },
            { "Attack", "Atacar" },
            { "Battle History", "Historial de batallas" },
            { "Treaty & War History", "Tratados y guerras" },
            { "Minimize", "Minimizar" },
            { "Expand", "Expandir" }
        };

        private static readonly Dictionary<string, string> PtPhrases = new Dictionary<string, string>
        {
            { "Turn-Based Online Strategy on Graph Paper", "Estratégia por turnos em papel quadriculado" },
            { "Commander Name...", "Nome do comandante..." },
            { "Create New Room", "Criar nova sala" },
            { "Join Room", "Entrar na sala" },
            { "Settings", "Configurações" },
            { "About", "Sobre" },
            { "Exit", "Sair" },
            { "CREATE NEW ROOM", "CRIAR NOVA SALA" },
            { "JOIN ROOM", "ENTRAR NA SALA" },
            { "ROOM LOBBY", "SALA DE ESPERA" },
            { "SETTINGS", "CONFIGURAÇÕES" },
            { "Back", "Voltar" },
            { "Offline / Solo Test", "Teste offline" },
            { "Create Online Room", "Criar sala online" },
            { "Join Online Room", "Entrar na sala online" },
            { "Copy Code", "Copiar código" },
            { "Leave Room", "Sair da sala" },
            { "Start Match", "Iniciar partida" },
            { "Waiting for Host...", "Aguardando o anfitrião..." },
            { "Players", "Jogadores" },
            { "Alliance Mode", "Modo de aliança" },
            { "Allow Betrayal", "Permitir traição" },
            { "Day 1 Duration", "Duração Dia 1" },
            { "Other Days", "Outros dias" },
            { "Draft Regions / Player", "Regiões / Jogador" },
            { "SELECT MAP", "SELECIONAR MAPA" },
            { "Music Volume", "Volume da música" },
            { "Mute", "Silenciar" },
            { "Unmute", "Ativar som" },
            { "Language:", "Idioma:" },

            { "Economy", "Economia" },
            { "Social", "Social" },
            { "Political", "Política" },
            { "Military", "Militar" },
            { "Diplomacy", "Diplomacia" },
            { "History", "Histórico" },
            { "COMMAND MENU", "MENU DE COMANDO" },
            { "Ready / End Day", "Pronto / Fim do dia" },
            { "Ready!", "Pronto!" },
            { "Auto Draft", "Draft Auto" },
            { "Auto Place", "Colocar Auto" },

            { "Wood", "Madeira" },
            { "Food", "Comida" },
            { "Stone", "Pedra" },
            { "Iron", "Ferro" },
            { "Gold", "Ouro" },
            { "Units", "Unidades" },
            { "Barracks", "Quartéis" },
            { "Navy", "Marinha" },
            { "Defense", "Defesa" },
            { "March", "Campanha" },
            { "Treaties", "Tratados" },
            { "Trade", "Comércio" },
            { "Ceasefire", "Cessar-fogo" },
            { "Alliance", "Aliança" },
            { "Military Access", "Acesso militar" },
            { "Trade Agreement", "Acordo comercial" },
            { "Declare War", "Declarar guerra" },
            { "Support", "Apoio" },
            { "Attack", "Atacar" },
            { "Battle History", "Histórico de batalhas" },
            { "Treaty & War History", "Tratados e guerras" },
            { "Minimize", "Minimizar" },
            { "Expand", "Expandir" }
        };

        private static readonly Dictionary<string, string> KoPhrases = new Dictionary<string, string>
        {
            { "Turn-Based Online Strategy on Graph Paper", "모눈종이 위의 온라인 턴제 전략 게임" },
            { "Commander Name...", "지휘관 이름..." },
            { "Create New Room", "새 방 만들기" },
            { "Join Room", "방 참가" },
            { "Settings", "설정" },
            { "About", "정보" },
            { "Exit", "종료" },
            { "CREATE NEW ROOM", "새 방 만들기" },
            { "JOIN ROOM", "방 참가" },
            { "ROOM LOBBY", "대기실" },
            { "SETTINGS", "설정" },
            { "Back", "뒤로" },
            { "Offline / Solo Test", "오프라인 테스트" },
            { "Create Online Room", "온라인 방 생성" },
            { "Join Online Room", "온라인 방 참가" },
            { "Copy Code", "코드 복사" },
            { "Leave Room", "방 나가기" },
            { "Start Match", "게임 시작" },
            { "Waiting for Host...", "호스트 대기 중..." },
            { "Players", "플레이어" },
            { "Alliance Mode", "동맹 모드" },
            { "Allow Betrayal", "배신 허용" },
            { "Day 1 Duration", "1일차 시간" },
            { "Other Days", "이후 날짜" },
            { "Draft Regions / Player", "인당 지역 수" },
            { "SELECT MAP", "지도 선택" },
            { "Music Volume", "음악 음량" },
            { "Mute", "음소거" },
            { "Unmute", "음소거 해제" },
            { "Language:", "언어:" },

            { "Economy", "경제" },
            { "Social", "사회" },
            { "Political", "정치" },
            { "Military", "군사" },
            { "Diplomacy", "외교" },
            { "History", "기록" },
            { "COMMAND MENU", "명령 메뉴" },
            { "Ready / End Day", "준비 / 하루 종료" },
            { "Ready!", "준비 완료!" },
            { "Auto Draft", "자동 드래프트" },
            { "Auto Place", "자동 배치" },

            { "Wood", "목재" },
            { "Food", "식량" },
            { "Stone", "석재" },
            { "Iron", "철" },
            { "Gold", "금" },
            { "Units", "병력" },
            { "Barracks", "병영" },
            { "Navy", "해군" },
            { "Defense", "방어" },
            { "March", "원정" },
            { "Treaties", "조약" },
            { "Trade", "무역" },
            { "Ceasefire", "휴전" },
            { "Alliance", "동맹" },
            { "Military Access", "통행권" },
            { "Trade Agreement", "무역 협정" },
            { "Declare War", "선전포고" },
            { "Support", "지원" },
            { "Attack", "공격" },
            { "Battle History", "전투 기록" },
            { "Treaty & War History", "조약 및 전쟁 기록" },
            { "Minimize", "최소화" },
            { "Expand", "확장" }
        };

        private static readonly Dictionary<string, string> JaPhrases = new Dictionary<string, string>
        {
            { "Turn-Based Online Strategy on Graph Paper", "方眼紙の上のオンラインターン制戦略" },
            { "Commander Name...", "司令官名..." },
            { "Create New Room", "ルーム作成" },
            { "Join Room", "ルーム参加" },
            { "Settings", "設定" },
            { "About", "ゲーム情報" },
            { "Exit", "終了" },
            { "CREATE NEW ROOM", "ルーム作成" },
            { "JOIN ROOM", "ルーム参加" },
            { "ROOM LOBBY", "待機室" },
            { "SETTINGS", "設定" },
            { "Back", "戻る" },
            { "Offline / Solo Test", "オフラインテスト" },
            { "Create Online Room", "オンライン作成" },
            { "Join Online Room", "オンライン参加" },
            { "Copy Code", "コードコピー" },
            { "Leave Room", "退出" },
            { "Start Match", "試合開始" },
            { "Waiting for Host...", "ホスト待機中..." },
            { "Players", "プレイヤー" },
            { "Alliance Mode", "同盟モード" },
            { "Allow Betrayal", "裏切り許可" },
            { "Day 1 Duration", "1日目の時間" },
            { "Other Days", "2日目以降" },
            { "Draft Regions / Player", "1人あたりの領地" },
            { "SELECT MAP", "マップ選択" },
            { "Music Volume", "音楽音量" },
            { "Mute", "ミュート" },
            { "Unmute", "ミュート解除" },
            { "Language:", "言語:" },

            { "Economy", "経済" },
            { "Social", "社会" },
            { "Political", "政治" },
            { "Military", "軍事" },
            { "Diplomacy", "外交" },
            { "History", "履歴" },
            { "COMMAND MENU", "コマンドメニュー" },
            { "Ready / End Day", "準備完了 / 日終了" },
            { "Ready!", "準備完了！" },
            { "Auto Draft", "自動選択" },
            { "Auto Place", "自動配置" },

            { "Wood", "木材" },
            { "Food", "食料" },
            { "Stone", "石材" },
            { "Iron", "鉄" },
            { "Gold", "金" },
            { "Units", "部隊" },
            { "Barracks", "兵舎" },
            { "Navy", "海軍" },
            { "Defense", "防衛" },
            { "March", "遠征" },
            { "Treaties", "条約" },
            { "Trade", "交易" },
            { "Ceasefire", "停戦" },
            { "Alliance", "同盟" },
            { "Military Access", "通行権" },
            { "Trade Agreement", "交易協定" },
            { "Declare War", "宣戦布告" },
            { "Support", "支援" },
            { "Attack", "攻撃" },
            { "Battle History", "戦闘履歴" },
            { "Treaty & War History", "条約・戦争履歴" },
            { "Minimize", "最小化" },
            { "Expand", "展開" }
        };

        private static readonly Dictionary<string, string> IdToEnglish = new Dictionary<string, string>
        {
            { "Capital", "Capital" }, { "Village", "Village" }, { "Town", "Town" },
            { "City", "City" }, { "Fortress", "Fortress" }, { "Harbor", "Harbor" },
            { "lumber_hut", "Lumber Hut" }, { "lumber_camp", "Lumber Camp" }, { "sawmill", "Sawmill" },
            { "stone_gatherer", "Stone Gatherer" }, { "stone_quarry", "Stone Quarry" }, { "stone_mine", "Stone Mine" },
            { "berry_gatherer", "Berry Gatherer" }, { "hunter_hut", "Hunter Hut" }, { "garden", "Garden" },
            { "farm", "Farm" }, { "fishing_boat", "Fishing Boat" }, { "fishing_ship", "Fishing Ship" },
            { "whaling_ship", "Whaling Ship" }, { "iron_smelter", "Iron Smelter" }, { "iron_mine", "Iron Mine" },
            { "river_gold", "River Gold Pan" }, { "gold_mine", "Gold Mine" },
            { "house", "House" }, { "stone_manor", "Stone Manor" }, { "pier", "Pier" }, { "dock", "Dock" },
            { "infantry_barracks", "Infantry Barracks" }, { "archery_barracks", "Archery Range" },
            { "horse_stable", "Horse Stable" }, { "cavalry_barracks", "Cavalry Barracks" }, { "siege_workshop", "Siege Workshop" },
            { "trade_guild", "Trade Guild" }, { "council_hall", "Council Hall" }, { "commander_guild", "Commander Guild" },
            { "wood_guild", "Wood Guild" }, { "stone_guild", "Stone Guild" }, { "food_guild", "Food Guild" },
            { "iron_guild", "Iron Guild" }, { "gold_guild", "Gold Guild" },
            { "swordsman_militia", "Swordsman Militia" }, { "spearman_militia", "Spearman Militia" },
            { "shield_soldier", "Shieldbearer" }, { "axeman", "Axeman" }, { "archer", "Archer" },
            { "composite_archer", "Composite Bow" }, { "heavy_crossbowman", "Heavy Crossbow" },
            { "light_cavalry", "Light Cavalry" }, { "heavy_cavalry", "Heavy Cavalry" }, { "lancer", "Lancer" },
            { "battering_ram", "Battering Ram" }, { "catapult", "Catapult" }, { "trebuchet", "Trebuchet" },
            { "WoodenWall", "Wooden Wall" }, { "WoodenGate", "Wooden Gate" }, { "StoneWall", "Stone Wall" },
            { "StoneGate", "Stone Gate" }, { "IronPortcullisGate", "Iron Gate" }
        };

        private static readonly Dictionary<string, string> IdToSpanish = new Dictionary<string, string>
        {
            { "Capital", "Capital" }, { "Village", "Aldea" }, { "Town", "Pueblo" },
            { "City", "Ciudad" }, { "Fortress", "Fortaleza" }, { "Harbor", "Puerto" },
            { "house", "Casa" }, { "stone_manor", "Mansión de Piedra" },
            { "farm", "Granja" }, { "sawmill", "Aserradero" }, { "stone_mine", "Mina de Piedra" },
            { "iron_mine", "Mina de Hierro" }, { "gold_mine", "Mina de Oro" },
            { "trade_guild", "Gremio Comercial" }, { "council_hall", "Salón del Consejo" }, { "commander_guild", "Gremio de Comandantes" }
        };

        private static readonly Dictionary<string, string> IdToPortuguese = new Dictionary<string, string>
        {
            { "Capital", "Capital" }, { "Village", "Aldeia" }, { "Town", "Vila" },
            { "City", "Cidade" }, { "Fortress", "Fortaleza" }, { "Harbor", "Porto" },
            { "house", "Casa" }, { "stone_manor", "Solar de Pedra" },
            { "farm", "Fazenda" }, { "sawmill", "Serraria" }, { "stone_mine", "Mina de Pedra" },
            { "iron_mine", "Mina de Ferro" }, { "gold_mine", "Mina de Ouro" },
            { "trade_guild", "Guilda Comercial" }, { "council_hall", "Conselho" }, { "commander_guild", "Guilda de Comandantes" }
        };

        private static readonly Dictionary<string, string> IdToKorean = new Dictionary<string, string>
        {
            { "Capital", "수도" }, { "Village", "마을" }, { "Town", "소도시" },
            { "City", "도시" }, { "Fortress", "요새" }, { "Harbor", "항구" },
            { "house", "집" }, { "stone_manor", "석조 저택" },
            { "farm", "농장" }, { "sawmill", "제재소" }, { "stone_mine", "채석장" },
            { "iron_mine", "철광산" }, { "gold_mine", "금광산" },
            { "trade_guild", "무역 길드" }, { "council_hall", "의회당" }, { "commander_guild", "지휘관 길드" }
        };

        private static readonly Dictionary<string, string> IdToJapanese = new Dictionary<string, string>
        {
            { "Capital", "首都" }, { "Village", "村" }, { "Town", "町" },
            { "City", "都市" }, { "Fortress", "要塞" }, { "Harbor", "港" },
            { "house", "家" }, { "stone_manor", "石造りの邸宅" },
            { "farm", "農場" }, { "sawmill", "製材所" }, { "stone_mine", "石切り場" },
            { "iron_mine", "鉄鉱山" }, { "gold_mine", "金鉱山" },
            { "trade_guild", "商業ギルド" }, { "council_hall", "評議会堂" }, { "commander_guild", "司令官ギルド" }
        };

        public static string Name(string id, string turkishFallback)
        {
            if (IsTurkish) return turkishFallback;
            if (!string.IsNullOrEmpty(id))
            {
                if (CurrentLanguage == GameLanguage.Spanish && IdToSpanish.TryGetValue(id, out string es)) return es;
                if (CurrentLanguage == GameLanguage.Portuguese && IdToPortuguese.TryGetValue(id, out string pt)) return pt;
                if (CurrentLanguage == GameLanguage.Korean && IdToKorean.TryGetValue(id, out string ko)) return ko;
                if (CurrentLanguage == GameLanguage.Japanese && IdToJapanese.TryGetValue(id, out string ja)) return ja;
                if (IdToEnglish.TryGetValue(id, out string en)) return en;
            }
            return turkishFallback;
        }

        public static string Res(ResourceType res)
        {
            switch (res)
            {
                case ResourceType.Wood: return T("Wood", "Odun");
                case ResourceType.Food: return T("Food", "Yemek");
                case ResourceType.Stone: return T("Stone", "Taş");
                case ResourceType.Iron: return T("Iron", "Demir");
                case ResourceType.Gold: return T("Gold", "Altın");
                default: return res.ToString();
            }
        }
    }
}
