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
        Japanese = 5,
        BrazilianPortuguese = 6,
        LatinAmericanSpanish = 7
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
                    current = (saved >= 0 && saved <= 7) ? (GameLanguage)saved : GameLanguage.English;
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
                case GameLanguage.LatinAmericanSpanish: return LookupWithFallback(EsLatamOverrides, EsPhrases, en);
                case GameLanguage.Portuguese: return Lookup(PtPhrases, en);
                case GameLanguage.BrazilianPortuguese: return LookupWithFallback(PtBrOverrides, PtPhrases, en);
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

        private static string LookupWithFallback(Dictionary<string, string> primary, Dictionary<string, string> fallback, string en)
        {
            if (string.IsNullOrEmpty(en)) return en;
            if (primary.TryGetValue(en, out string val)) return val;
            if (fallback.TryGetValue(en, out string fb)) return fb;
            return en;
        }

        // Brezilya Portekizcesi (PT-BR) bölgesel farklılıkları (kalan ifadeler PtPhrases'ten gelir)
        private static readonly Dictionary<string, string> PtBrOverrides = new Dictionary<string, string>
        {
            { "Create Online Room", "Criar sala on-line" },
            { "Join Online Room", "Entrar em sala on-line" },
            { "Waiting for Host...", "Aguardando o host..." },
            { "Players", "Jogadores" },
            { "Settings", "Configurações" },
            { "Team", "Equipe" },
            { "Train Units", "Treinar unidades" },
            { "Already Owned", "Você já possui" },
            { "Missing - Build in Barracks Tab", "Faltando - Construa nos Quartéis" },
            { "History", "Histórico" },
            { "Ready / End Day", "Pronto / Encerrar dia" },
            { "Enter: Chat | Esc: Menu", "Enter: Chat | Esc: Menu" },
            { "Return to Main Menu", "Voltar ao menu principal" },
            { "Tutorial Complete - Return to Menu", "Tutorial concluído - Voltar ao menu" },
            { "Cancel", "Cancelar" },
            { "Confirm", "Confirmar" },
            { "Unlocked", "Liberado" },
            { "Locked", "Bloqueado" },
            { "Turn-Based Online Strategy on Graph Paper", "Estratégia por turnos on-line no papel quadriculado" },
            { "Live Simultaneous Diplomacy & Treaties", "Diplomacia e tratados simultâneos em tempo real" },
            { "View on Map", "Ver no mapa" }
        };

        // Latin Amerika İspanyolcası (ES-419) bölgesel farklılıkları (kalan ifadeler EsPhrases'ten gelir)
        private static readonly Dictionary<string, string> EsLatamOverrides = new Dictionary<string, string>
        {
            { "Create Online Room", "Crear sala en línea" },
            { "Join Online Room", "Unirse a sala en línea" },
            { "Waiting for Host...", "Esperando al anfitrión..." },
            { "Settings", "Configuración" },
            { "SETTINGS", "CONFIGURACIÓN" },
            { "Already Owned", "Ya lo tienes" },
            { "Missing - Build in Barracks Tab", "Falta - Construye en Cuarteles" },
            { "Train Units", "Entrenar unidades" },
            { "Turn-Based Online Strategy on Graph Paper", "Estrategia en línea por turnos en papel cuadriculado" },
            { "Live Simultaneous Diplomacy & Treaties", "Diplomacia y tratados simultáneos en vivo" },
            { "View on Map", "Ver en el mapa" },
            { "Return to Main Menu", "Regresar al menú principal" },
            { "Tutorial Complete - Return to Menu", "Tutorial completado - Volver al menú" },
            { "Ready / End Day", "Listo / Terminar día" },
            { "Enter: Chat | Esc: Menu", "Enter: Chat | Esc: Menú" },
            { "Unlocked", "Desbloqueado" },
            { "Locked", "Bloqueado" },
            { "Cancel", "Cancelar" },
            { "Confirm", "Confirmar" }
        };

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
            { "Tutorial", "Tutorial" },
            { "CREATE NEW ROOM", "CREAR NUEVA SALA" },
            { "JOIN ROOM", "UNIRSE A SALA" },
            { "ROOM LOBBY", "SALA DE ESPERA" },
            { "SETTINGS", "AJUSTES" },
            { "Back", "Atrás" },
            { "Continue", "Continuar" },
            { "Cancel", "Cancelar" },
            { "Confirm", "Confirmar" },
            { "Close", "Cerrar" },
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
            { "SELECT DIMENSION", "SELECCIONAR DIMENSIÓN" },
            { "Unlocked", "Desbloqueado" },
            { "Locked", "Bloqueado" },
            { "Music Volume", "Volumen de música" },
            { "SFX Volume", "Volumen de efectos" },
            { "Mute", "Silenciar" },
            { "Unmute", "Activar sonido" },
            { "Language:", "Idioma:" },
            { "Bot Commander", "Comandante Bot" },

            // HUD & Categories
            { "Economy", "Economía" },
            { "Social", "Social" },
            { "Political", "Política" },
            { "Military", "Militar" },
            { "Diplomacy", "Diplomacia" },
            { "Army", "Ejército" },
            { "History", "Historial" },
            { "COMMAND MENU", "MENÚ DE MANDO" },
            { "Ready / End Day", "Listo / Fin del día" },
            { "Ready!", "¡Listo!" },
            { "Auto Draft", "Draft Auto" },
            { "Auto Place", "Colocar Auto" },
            { "REGION SELECTION PHASE", "FASE DE SELECCIÓN DE REGIÓN" },
            { "LAST 15 SECONDS!", "¡ÚLTIMOS 15 SEGUNDOS!" },
            { "Enter: Chat | Esc: Menu", "Enter: Chat | Esc: Menú" },

            // Resources & Subtabs
            { "Wood", "Madera" },
            { "Food", "Comida" },
            { "Stone", "Piedra" },
            { "Iron", "Hierro" },
            { "Gold", "Oro" },
            { "Free", "Gratis" },
            { "Cost", "Costo" },
            { "Workers", "Trabajadores" },
            { "Idle Workers", "Trabajadores libres" },
            { "Daily Output", "Producción diaria" },
            { "Capacity", "Capacidad" },
            { "Cap", "Cap." },
            { "Build", "Construir" },
            { "Already Owned", "Ya lo posees" },
            { "Owned", "Disponible" },
            { "Missing - Build in Barracks Tab", "Falta - Construye en Cuarteles" },
            { "Required Barracks: ", "Cuartel requerido: " },
            { "Units", "Unidades" },
            { "Train Units", "Entrenar tropas" },
            { "Infantry", "Infantería" },
            { "Ranged", "A distancia" },
            { "Cavalry", "Caballería" },
            { "Siege Machine", "Máquina de asedio" },
            { "Siege", "Asedio" },
            { "Barracks", "Cuarteles" },
            { "Navy", "Armada" },
            { "Defense", "Defensa" },
            { "March", "Campaña" },
            { "War", "Guerra" },
            { "Armies", "Ejércitos" },
            { "Garrison", "Guarnición" },
            { "View on Map", "Ver en el mapa" },
            { "Negotiate", "Negociar" },
            { "Treaties", "Tratados" },
            { "Trade", "Comercio" },
            { "Exchange", "Conversión" },
            { "Convert", "Convertir" },
            { "Ceasefire", "Alto el fuego" },
            { "Alliance", "Alianza" },
            { "Peace", "Paz" },
            { "Tribute", "Tributo" },
            { "Ally", "Aliado" },
            { "AT WAR", "EN GUERRA" },
            { "Neutral", "Neutral" },
            { "Declare War", "Declarar guerra" },
            { "Privileges", "Privilegios" },
            { "Support", "Apoyo" },
            { "Attack", "Atacar" },
            { "Battle History", "Historial de batallas" },
            { "Treaty & War History", "Tratados y guerras" },
            { "Minimize", "Minimizar" },
            { "Expand", "Expandir" },
            { "HP", "PV" },
            { "DMG", "DAÑO" },
            { "RNG", "ALC" },
            { "Pop", "Pob" },
            { "Ships", "Barcos" },
            { "Rotate", "Rotar" },
            { "Westvale", "Valle Oeste" },
            { "Eastcrest", "Cresta Este" },

            // Diplomacy
            { "Live Simultaneous Diplomacy & Treaties", "Diplomacia y tratados simultáneos en vivo" },
            { "ON", "ACTIVADO" },
            { "OFF", "DESACTIVADO" },
            { "days left", "días restantes" },
            { "d", "d" },

            // Graph / Victory / Tutorial
            { "PLAYERS", "JUGADORES" },
            { "Score", "Puntuación" },
            { "Soldiers", "Soldados" },
            { "Defeated", "Derrotado" },
            { "Return to Main Menu", "Volver al menú principal" },
            { "Tutorial Complete - Return to Menu", "Tutorial completo - Volver al menú" },
            { "TUTORIAL COMPLETED! GRAPH & STATS SCREEN", "¡TUTORIAL COMPLETADO! PANTALLA DE GRÁFICOS" },
            { "TUTORIAL STARTED", "TUTORIAL INICIADO" },
            { "TUTORIAL STARTED!", "¡TUTORIAL INICIADO!" },
            { "Main Score Over Days (Soldiers + Workers + Victories + Resources)", "Puntuación principal por días (Soldados + Trabajadores + Victorias + Recursos)" },
            { "Soldier Count Over Days", "Cantidad de soldados por días" },
            { "Worker Count Over Days", "Cantidad de trabajadores por días" },
            { "Cumulative Produced Wood", "Madera producida acumulada" },
            { "Cumulative Produced Food", "Comida producida acumulada" },
            { "Cumulative Produced Stone", "Piedra producida acumulada" },
            { "Cumulative Produced Iron", "Hierro producido acumulado" },
            { "Cumulative Produced Gold", "Oro producido acumulado" }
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
            { "Tutorial", "Tutorial" },
            { "CREATE NEW ROOM", "CRIAR NOVA SALA" },
            { "JOIN ROOM", "ENTRAR NA SALA" },
            { "ROOM LOBBY", "SALA DE ESPERA" },
            { "SETTINGS", "CONFIGURAÇÕES" },
            { "Back", "Voltar" },
            { "Continue", "Continuar" },
            { "Cancel", "Cancelar" },
            { "Confirm", "Confirmar" },
            { "Close", "Fechar" },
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
            { "SELECT DIMENSION", "SELECIONAR DIMENSÃO" },
            { "Unlocked", "Desbloqueado" },
            { "Locked", "Bloqueado" },
            { "Music Volume", "Volume da música" },
            { "SFX Volume", "Volume dos efeitos" },
            { "Mute", "Silenciar" },
            { "Unmute", "Ativar som" },
            { "Language:", "Idioma:" },
            { "Bot Commander", "Comandante Bot" },

            { "Economy", "Economia" },
            { "Social", "Social" },
            { "Political", "Política" },
            { "Military", "Militar" },
            { "Diplomacy", "Diplomacia" },
            { "Army", "Exército" },
            { "History", "Histórico" },
            { "COMMAND MENU", "MENU DE COMANDO" },
            { "Ready / End Day", "Pronto / Fim do dia" },
            { "Ready!", "Pronto!" },
            { "Auto Draft", "Draft Auto" },
            { "Auto Place", "Colocar Auto" },
            { "REGION SELECTION PHASE", "FASE DE SELEÇÃO DE REGIÃO" },
            { "LAST 15 SECONDS!", "ÚLTIMOS 15 SEGUNDOS!" },
            { "Enter: Chat | Esc: Menu", "Enter: Chat | Esc: Menu" },

            { "Wood", "Madeira" },
            { "Food", "Comida" },
            { "Stone", "Pedra" },
            { "Iron", "Ferro" },
            { "Gold", "Ouro" },
            { "Free", "Grátis" },
            { "Cost", "Custo" },
            { "Workers", "Trabalhadores" },
            { "Idle Workers", "Trabalhadores livres" },
            { "Daily Output", "Produção diária" },
            { "Capacity", "Capacidade" },
            { "Cap", "Cap." },
            { "Build", "Construir" },
            { "Already Owned", "Já possui" },
            { "Owned", "Disponível" },
            { "Missing - Build in Barracks Tab", "Falta - Construa nos Quartéis" },
            { "Required Barracks: ", "Quartel necessário: " },
            { "Units", "Unidades" },
            { "Train Units", "Treinar tropas" },
            { "Infantry", "Infantaria" },
            { "Ranged", "À distância" },
            { "Cavalry", "Cavalaria" },
            { "Siege Machine", "Máquina de cerco" },
            { "Siege", "Cerco" },
            { "Barracks", "Quartéis" },
            { "Navy", "Marinha" },
            { "Defense", "Defesa" },
            { "March", "Campanha" },
            { "War", "Guerra" },
            { "Armies", "Exércitos" },
            { "Garrison", "Guarnição" },
            { "View on Map", "Ver no mapa" },
            { "Negotiate", "Negociar" },
            { "Treaties", "Tratados" },
            { "Trade", "Comércio" },
            { "Exchange", "Conversão" },
            { "Convert", "Converter" },
            { "Ceasefire", "Cessar-fogo" },
            { "Alliance", "Aliança" },
            { "Peace", "Paz" },
            { "Tribute", "Tributo" },
            { "Ally", "Aliado" },
            { "AT WAR", "EM GUERRA" },
            { "Neutral", "Neutro" },
            { "Declare War", "Declarar guerra" },
            { "Privileges", "Privilégios" },
            { "Support", "Apoio" },
            { "Attack", "Atacar" },
            { "Battle History", "Histórico de batalhas" },
            { "Treaty & War History", "Tratados e guerras" },
            { "Minimize", "Minimizar" },
            { "Expand", "Expandir" },
            { "HP", "PV" },
            { "DMG", "DANO" },
            { "RNG", "ALC" },
            { "Pop", "Pop" },
            { "Ships", "Navios" },
            { "Rotate", "Girar" },
            { "Westvale", "Vale Oeste" },
            { "Eastcrest", "Crista Leste" },

            { "Live Simultaneous Diplomacy & Treaties", "Diplomacia e tratados simultâneos ao vivo" },
            { "ON", "LIGADO" },
            { "OFF", "DESLIGADO" },
            { "days left", "dias restantes" },
            { "d", "d" },

            { "PLAYERS", "JOGADORES" },
            { "Score", "Pontuação" },
            { "Soldiers", "Soldados" },
            { "Defeated", "Derrotado" },
            { "Return to Main Menu", "Voltar ao menu principal" },
            { "Tutorial Complete - Return to Menu", "Tutorial concluído - Voltar ao menu" },
            { "TUTORIAL COMPLETED! GRAPH & STATS SCREEN", "TUTORIAL CONCLUÍDO! TELA DE GRÁFICOS" },
            { "TUTORIAL STARTED", "TUTORIAL INICIADO" },
            { "TUTORIAL STARTED!", "TUTORIAL INICIADO!" },
            { "Main Score Over Days (Soldiers + Workers + Victories + Resources)", "Pontuação principal por dias (Soldados + Trabalhadores + Vitórias + Recursos)" },
            { "Soldier Count Over Days", "Soldados ao longo dos dias" },
            { "Worker Count Over Days", "Trabalhadores ao longo dos dias" },
            { "Cumulative Produced Wood", "Madeira produzida acumulada" },
            { "Cumulative Produced Food", "Comida produzida acumulada" },
            { "Cumulative Produced Stone", "Pedra produzida acumulada" },
            { "Cumulative Produced Iron", "Ferro produzido acumulado" },
            { "Cumulative Produced Gold", "Ouro produzido acumulado" }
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
            { "Tutorial", "튜토리얼" },
            { "CREATE NEW ROOM", "새 방 만들기" },
            { "JOIN ROOM", "방 참가" },
            { "ROOM LOBBY", "대기실" },
            { "SETTINGS", "설정" },
            { "Back", "뒤로" },
            { "Continue", "계속" },
            { "Cancel", "취소" },
            { "Confirm", "확인" },
            { "Close", "닫기" },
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
            { "SELECT DIMENSION", "차원 선택" },
            { "Unlocked", "잠금 해제" },
            { "Locked", "잠김" },
            { "Music Volume", "음악 음량" },
            { "SFX Volume", "효과음 음량" },
            { "Mute", "음소거" },
            { "Unmute", "음소거 해제" },
            { "Language:", "언어:" },
            { "Bot Commander", "봇 지휘관" },

            { "Economy", "경제" },
            { "Social", "사회" },
            { "Political", "정치" },
            { "Military", "군사" },
            { "Diplomacy", "외교" },
            { "Army", "군대" },
            { "History", "기록" },
            { "COMMAND MENU", "명령 메뉴" },
            { "Ready / End Day", "준비 / 하루 종료" },
            { "Ready!", "준비 완료!" },
            { "Auto Draft", "자동 선택" },
            { "Auto Place", "자동 배치" },
            { "REGION SELECTION PHASE", "지역 선택 단계" },
            { "LAST 15 SECONDS!", "남은 시간 15초!" },
            { "Enter: Chat | Esc: Menu", "Enter: 채팅 | Esc: 메뉴" },

            { "Wood", "목재" },
            { "Food", "식량" },
            { "Stone", "석재" },
            { "Iron", "철" },
            { "Gold", "금" },
            { "Free", "무료" },
            { "Cost", "비용" },
            { "Workers", "일꾼" },
            { "Idle Workers", "유휴 일꾼" },
            { "Daily Output", "일일 생산" },
            { "Capacity", "수용량" },
            { "Cap", "칸" },
            { "Build", "건설" },
            { "Already Owned", "보유 중" },
            { "Owned", "보유" },
            { "Missing - Build in Barracks Tab", "없음 - 병영 탭에서 건설" },
            { "Required Barracks: ", "필요한 병영: " },
            { "Units", "병력" },
            { "Train Units", "병력 생산" },
            { "Infantry", "보병" },
            { "Ranged", "원거리" },
            { "Cavalry", "기병" },
            { "Siege Machine", "공성 무기" },
            { "Siege", "공성" },
            { "Barracks", "병영" },
            { "Navy", "해군" },
            { "Defense", "방어" },
            { "March", "원정" },
            { "War", "전쟁" },
            { "Armies", "군대" },
            { "Garrison", "수비대" },
            { "View on Map", "지도에서 보기" },
            { "Negotiate", "협상" },
            { "Treaties", "조약" },
            { "Trade", "무역" },
            { "Exchange", "자원 교환" },
            { "Convert", "변환" },
            { "Ceasefire", "휴전" },
            { "Alliance", "동맹" },
            { "Peace", "평화" },
            { "Tribute", "조공" },
            { "Ally", "동맹" },
            { "AT WAR", "전쟁 중" },
            { "Neutral", "중립" },
            { "Declare War", "선전포고" },
            { "Privileges", "특권 조항" },
            { "Support", "지원" },
            { "Attack", "공격" },
            { "Battle History", "전투 기록" },
            { "Treaty & War History", "조약 및 전쟁 기록" },
            { "Minimize", "최소화" },
            { "Expand", "확장" },
            { "HP", "체력" },
            { "DMG", "공격력" },
            { "RNG", "사거리" },
            { "Pop", "인구" },
            { "Ships", "함선" },
            { "Rotate", "회전" },
            { "Westvale", "서부 계곡" },
            { "Eastcrest", "동부 언덕" },

            { "Live Simultaneous Diplomacy & Treaties", "실시간 동시 외교 및 조약 테이블" },
            { "ON", "켜짐" },
            { "OFF", "꺼짐" },
            { "days left", "일 남음" },
            { "d", "일" },

            { "PLAYERS", "플레이어" },
            { "Score", "점수" },
            { "Soldiers", "병사 수" },
            { "Defeated", "패배" },
            { "Return to Main Menu", "메인 메뉴로 돌아가기" },
            { "Tutorial Complete - Return to Menu", "튜토리얼 완료 - 메인 메뉴로" },
            { "TUTORIAL COMPLETED! GRAPH & STATS SCREEN", "튜토리얼 완료! 그래프 및 통계" },
            { "TUTORIAL STARTED", "튜토리얼 시작" },
            { "TUTORIAL STARTED!", "튜토리얼 시작!" },
            { "Main Score Over Days (Soldiers + Workers + Victories + Resources)", "일별 종합 점수 (병사 + 일꾼 + 승리 + 생산)" },
            { "Soldier Count Over Days", "일별 병사 수" },
            { "Worker Count Over Days", "일별 일꾼 수" },
            { "Cumulative Produced Wood", "누적 생산 목재" },
            { "Cumulative Produced Food", "누적 생산 식량" },
            { "Cumulative Produced Stone", "누적 생산 석재" },
            { "Cumulative Produced Iron", "누적 생산 철" },
            { "Cumulative Produced Gold", "누적 생산 금" }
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
            { "Tutorial", "チュートリアル" },
            { "CREATE NEW ROOM", "ルーム作成" },
            { "JOIN ROOM", "ルーム参加" },
            { "ROOM LOBBY", "待機室" },
            { "SETTINGS", "設定" },
            { "Back", "戻る" },
            { "Continue", "次へ" },
            { "Cancel", "キャンセル" },
            { "Confirm", "確認" },
            { "Close", "閉じる" },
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
            { "SELECT DIMENSION", "ディメンション選択" },
            { "Unlocked", "解放済み" },
            { "Locked", "ロック中" },
            { "Music Volume", "音楽音量" },
            { "SFX Volume", "効果音音量" },
            { "Mute", "ミュート" },
            { "Unmute", "ミュート解除" },
            { "Language:", "言語:" },
            { "Bot Commander", "ボット司令官" },

            { "Economy", "経済" },
            { "Social", "社会" },
            { "Political", "政治" },
            { "Military", "軍事" },
            { "Diplomacy", "外交" },
            { "Army", "軍隊" },
            { "History", "履歴" },
            { "COMMAND MENU", "コマンドメニュー" },
            { "Ready / End Day", "準備完了 / 日終了" },
            { "Ready!", "準備完了！" },
            { "Auto Draft", "自動選択" },
            { "Auto Place", "自動配置" },
            { "REGION SELECTION PHASE", "領地選択フェーズ" },
            { "LAST 15 SECONDS!", "残り15秒！" },
            { "Enter: Chat | Esc: Menu", "Enter: チャット | Esc: メニュー" },

            { "Wood", "木材" },
            { "Food", "食料" },
            { "Stone", "石材" },
            { "Iron", "鉄" },
            { "Gold", "金" },
            { "Free", "無料" },
            { "Cost", "コスト" },
            { "Workers", "労働者" },
            { "Idle Workers", "待機労働者" },
            { "Daily Output", "日産量" },
            { "Capacity", "収容数" },
            { "Cap", "枠" },
            { "Build", "建設" },
            { "Already Owned", "所有済み" },
            { "Owned", "所有" },
            { "Missing - Build in Barracks Tab", "未建設 - 兵舎タブで建設" },
            { "Required Barracks: ", "必要な兵舎: " },
            { "Units", "部隊" },
            { "Train Units", "部隊生産" },
            { "Infantry", "歩兵" },
            { "Ranged", "遠距離" },
            { "Cavalry", "騎兵" },
            { "Siege Machine", "攻城兵器" },
            { "Siege", "攻城" },
            { "Barracks", "兵舎" },
            { "Navy", "海軍" },
            { "Defense", "防衛" },
            { "March", "遠征" },
            { "War", "戦争" },
            { "Armies", "軍団" },
            { "Garrison", "駐屯隊" },
            { "View on Map", "マップで見る" },
            { "Negotiate", "交渉" },
            { "Treaties", "条約" },
            { "Trade", "交易" },
            { "Exchange", "資源変換" },
            { "Convert", "変換" },
            { "Ceasefire", "停戦" },
            { "Alliance", "同盟" },
            { "Peace", "和平" },
            { "Tribute", "朝貢" },
            { "Ally", "同盟" },
            { "AT WAR", "交戦中" },
            { "Neutral", "中立" },
            { "Declare War", "宣戦布告" },
            { "Privileges", "特権条項" },
            { "Support", "支援" },
            { "Attack", "攻撃" },
            { "Battle History", "戦闘履歴" },
            { "Treaty & War History", "条約・戦争履歴" },
            { "Minimize", "最小化" },
            { "Expand", "展開" },
            { "HP", "体力" },
            { "DMG", "攻撃" },
            { "RNG", "射程" },
            { "Pop", "人口" },
            { "Ships", "艦船" },
            { "Rotate", "回転" },
            { "Westvale", "西の谷" },
            { "Eastcrest", "東の丘" },

            { "Live Simultaneous Diplomacy & Treaties", "リアルタイム同時外交・条約テーブル" },
            { "ON", "オン" },
            { "OFF", "オフ" },
            { "days left", "日残り" },
            { "d", "日" },

            { "PLAYERS", "プレイヤー" },
            { "Score", "スコア" },
            { "Soldiers", "兵士数" },
            { "Defeated", "敗北" },
            { "Return to Main Menu", "メインメニューに戻る" },
            { "Tutorial Complete - Return to Menu", "チュートリアル完了 - メニューへ" },
            { "TUTORIAL COMPLETED! GRAPH & STATS SCREEN", "チュートリアル完了！グラフ画面" },
            { "TUTORIAL STARTED", "チュートリアル開始" },
            { "TUTORIAL STARTED!", "チュートリアル開始！" },
            { "Main Score Over Days (Soldiers + Workers + Victories + Resources)", "日別メインスコア (兵士 + 労働者 + 勝利 + 生産)" },
            { "Soldier Count Over Days", "日別兵士数" },
            { "Worker Count Over Days", "日別労働者数" },
            { "Cumulative Produced Wood", "累計生産木材" },
            { "Cumulative Produced Food", "累計生産食料" },
            { "Cumulative Produced Stone", "累計生産石材" },
            { "Cumulative Produced Iron", "累計生産鉄" },
            { "Cumulative Produced Gold", "累計生産金" }
        };

        private static readonly Dictionary<string, string> IdToEnglish = new Dictionary<string, string>
        {
            { "Capital", "Capital" }, { "Village", "Village" }, { "Town", "Town" },
            { "City", "City" }, { "Fortress", "Fortress" }, { "Harbor", "Harbor" },
            { "lumber_hut", "Lumber Hut" }, { "lumber_camp", "Lumber Camp" }, { "sawmill", "Sawmill" }, { "timber_camp", "Timber Camp" },
            { "stone_gatherer", "Stone Gatherer" }, { "stone_quarry", "Stone Quarry" }, { "stone_mine", "Stone Mine" },
            { "berry_gatherer", "Berry Gatherer" }, { "hunter_hut", "Hunter Hut" }, { "garden", "Garden" },
            { "farm", "Farm" }, { "fishing_boat", "Fishing Boat" }, { "fishing_ship", "Fishing Ship" },
            { "whaling_ship", "Whaling Ship" }, { "iron_smelter", "Iron Smelter" }, { "iron_mine", "Iron Mine" },
            { "river_gold", "River Gold Pan" }, { "gold_mine", "Gold Mine" },
            { "house", "House" }, { "stone_manor", "Stone Manor" }, { "pier", "Pier" }, { "dock", "Dock" },
            { "infantry_barracks", "Infantry Barracks" }, { "archery_barracks", "Archery Range" },
            { "horse_stable", "Horse Stable" }, { "cavalry_barracks", "Cavalry Barracks" }, { "siege_workshop", "Siege Workshop" },
            { "trade_guild", "Trade Guild" }, { "commander_guild", "Commander Guild" }, { "captain_guild", "Captain Guild" },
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
            { "lumber_hut", "Cabaña de Leñador" }, { "lumber_camp", "Campamento Maderero" }, { "sawmill", "Aserradero" }, { "timber_camp", "Campamento de Madera" },
            { "stone_gatherer", "Recolector de Piedra" }, { "stone_quarry", "Cantera" }, { "stone_mine", "Mina de Piedra" },
            { "berry_gatherer", "Recolector de Bayas" }, { "hunter_hut", "Cabaña de Caza" }, { "garden", "Huerto" }, { "farm", "Granja" },
            { "iron_smelter", "Fundición de Hierro" }, { "iron_mine", "Mina de Hierro" }, { "river_gold", "Lavado de Oro" }, { "gold_mine", "Mina de Oro" },
            { "house", "Casa" }, { "stone_manor", "Mansión de Piedra" }, { "pier", "Muelle" }, { "dock", "Astillero" },
            { "infantry_barracks", "Cuartel de Infantería" }, { "archery_barracks", "Campo de Arqueros" },
            { "horse_stable", "Establo" }, { "cavalry_barracks", "Cuartel de Caballería" }, { "siege_workshop", "Taller de Asedio" },
            { "trade_guild", "Gremio Comercial" }, { "commander_guild", "Gremio de Comandantes" }, { "captain_guild", "Gremio de Capitanes" },
            { "swordsman_militia", "Espadachín" }, { "spearman_militia", "Lancero" }, { "shield_soldier", "Portador de Escudo" }, { "axeman", "Hachero" },
            { "archer", "Arquero" }, { "composite_archer", "Arco Compuesto" }, { "heavy_crossbowman", "Ballestero Pesado" },
            { "light_cavalry", "Caballería Ligera" }, { "heavy_cavalry", "Caballería Pesada" }, { "lancer", "Piquero Montado" },
            { "battering_ram", "Ariete" }, { "catapult", "Catapulta" }, { "trebuchet", "Trabuquete" }
        };

        private static readonly Dictionary<string, string> IdToPortuguese = new Dictionary<string, string>
        {
            { "Capital", "Capital" }, { "Village", "Aldeia" }, { "Town", "Vila" },
            { "City", "Cidade" }, { "Fortress", "Fortaleza" }, { "Harbor", "Porto" },
            { "lumber_hut", "Cabana de Lenhador" }, { "lumber_camp", "Acampamento Madeireiro" }, { "sawmill", "Serraria" }, { "timber_camp", "Campo de Madeira" },
            { "stone_gatherer", "Coletor de Pedra" }, { "stone_quarry", "Pedreira" }, { "stone_mine", "Mina de Pedra" },
            { "berry_gatherer", "Coletor de Frutas" }, { "hunter_hut", "Cabana de Caça" }, { "garden", "Horta" }, { "farm", "Fazenda" },
            { "iron_smelter", "Forja de Ferro" }, { "iron_mine", "Mina de Ferro" }, { "river_gold", "Garimpo de Rio" }, { "gold_mine", "Mina de Ouro" },
            { "house", "Casa" }, { "stone_manor", "Solar de Pedra" }, { "pier", "Píer" }, { "dock", "Doca" },
            { "infantry_barracks", "Quartel de Infantaria" }, { "archery_barracks", "Campo de Arqueiros" },
            { "horse_stable", "Estábulo" }, { "cavalry_barracks", "Quartel de Cavalaria" }, { "siege_workshop", "Oficina de Cerco" },
            { "trade_guild", "Guilda Comercial" }, { "commander_guild", "Guilda de Comandantes" }, { "captain_guild", "Guilda de Capitães" },
            { "swordsman_militia", "Espadachim" }, { "spearman_militia", "Lanceiro" }, { "shield_soldier", "Escudeiro" }, { "axeman", "Machadeiro" },
            { "archer", "Arqueiro" }, { "composite_archer", "Arco Composto" }, { "heavy_crossbowman", "Besteiro Pesado" },
            { "light_cavalry", "Cavalaria Leve" }, { "heavy_cavalry", "Cavalaria Pesada" }, { "lancer", "Lanceiro Montado" },
            { "battering_ram", "Aríete" }, { "catapult", "Catapulta" }, { "trebuchet", "Trabuco" }
        };

        private static readonly Dictionary<string, string> IdToKorean = new Dictionary<string, string>
        {
            { "Capital", "수도" }, { "Village", "마을" }, { "Town", "소도시" },
            { "City", "도시" }, { "Fortress", "요새" }, { "Harbor", "항구" },
            { "lumber_hut", "벌목 오두막" }, { "lumber_camp", "벌목 캠프" }, { "sawmill", "제재소" }, { "timber_camp", "목재소" },
            { "stone_gatherer", "채석꾼" }, { "stone_quarry", "채석터" }, { "stone_mine", "채석장" },
            { "berry_gatherer", "열매 채집소" }, { "hunter_hut", "사냥꾼 오두막" }, { "garden", "텃밭" }, { "farm", "농장" },
            { "iron_smelter", "철 제련소" }, { "iron_mine", "철광산" }, { "river_gold", "사금 채취소" }, { "gold_mine", "금광산" },
            { "house", "집" }, { "stone_manor", "석조 저택" }, { "pier", "부두" }, { "dock", "조선소" },
            { "infantry_barracks", "보병 병영" }, { "archery_barracks", "궁병 병영" },
            { "horse_stable", "마구간" }, { "cavalry_barracks", "기병 병영" }, { "siege_workshop", "공성 작업장" },
            { "trade_guild", "무역 길드" }, { "commander_guild", "지휘관 길드" }, { "captain_guild", "선장 길드" },
            { "swordsman_militia", "검병" }, { "spearman_militia", "창병" }, { "shield_soldier", "방패병" }, { "axeman", "도끼병" },
            { "archer", "궁수" }, { "composite_archer", "합성궁수" }, { "heavy_crossbowman", "중석궁병" },
            { "light_cavalry", "경기병" }, { "heavy_cavalry", "중기병" }, { "lancer", "창기병" },
            { "battering_ram", "공성추" }, { "catapult", "투석기" }, { "trebuchet", "트레뷰셋" }
        };

        private static readonly Dictionary<string, string> IdToJapanese = new Dictionary<string, string>
        {
            { "Capital", "首都" }, { "Village", "村" }, { "Town", "町" },
            { "City", "都市" }, { "Fortress", "要塞" }, { "Harbor", "港" },
            { "lumber_hut", "木こりの小屋" }, { "lumber_camp", "伐採キャンプ" }, { "sawmill", "製材所" }, { "timber_camp", "木材所" },
            { "stone_gatherer", "石集め場" }, { "stone_quarry", "採石場" }, { "stone_mine", "石切り鉱山" },
            { "berry_gatherer", "木の実採集所" }, { "hunter_hut", "狩人の小屋" }, { "garden", "菜園" }, { "farm", "農場" },
            { "iron_smelter", "製鉄所" }, { "iron_mine", "鉄鉱山" }, { "river_gold", "砂金採り場" }, { "gold_mine", "金鉱山" },
            { "house", "家" }, { "stone_manor", "石造りの邸宅" }, { "pier", "桟橋" }, { "dock", "ドック" },
            { "infantry_barracks", "歩兵兵舎" }, { "archery_barracks", "弓兵兵舎" },
            { "horse_stable", "厩舎" }, { "cavalry_barracks", "騎兵兵舎" }, { "siege_workshop", "攻城工房" },
            { "trade_guild", "商業ギルド" }, { "commander_guild", "司令官ギルド" }, { "captain_guild", "艦長ギルド" },
            { "swordsman_militia", "剣兵" }, { "spearman_militia", "槍兵" }, { "shield_soldier", "盾兵" }, { "axeman", "斧兵" },
            { "archer", "弓兵" }, { "composite_archer", "複合弓兵" }, { "heavy_crossbowman", "重弩兵" },
            { "light_cavalry", "軽騎兵" }, { "heavy_cavalry", "重騎兵" }, { "lancer", "槍騎兵" },
            { "battering_ram", "破城槌" }, { "catapult", "投石器" }, { "trebuchet", "トレビュシェット" }
        };

        public static string Name(string id, string turkishFallback)
        {
            if (IsTurkish) return turkishFallback;
            if (!string.IsNullOrEmpty(id))
            {
                if ((CurrentLanguage == GameLanguage.Spanish || CurrentLanguage == GameLanguage.LatinAmericanSpanish) && IdToSpanish.TryGetValue(id, out string es)) return es;
                if ((CurrentLanguage == GameLanguage.Portuguese || CurrentLanguage == GameLanguage.BrazilianPortuguese) && IdToPortuguese.TryGetValue(id, out string pt)) return pt;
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
