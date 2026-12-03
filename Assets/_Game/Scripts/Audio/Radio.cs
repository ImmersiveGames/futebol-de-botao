using System.Collections.Generic;
using UnityEngine;

namespace FutebolDeBotao
{
    /// <summary>
    /// Músicas da partida, gravado em <see cref="SaveData.SettingsData.radio"/>:
    /// <list type="bullet">
    /// <item>Rádio (padrão): a lista do jogador (tela da Rádio), com as marcadas tocando cada uma
    /// <see cref="SaveData.RadioSlot.plays"/> vezes, na ordem sorteada (Aleatória) ou na ordem da lista (Em sequência);</item>
    /// <item>uma música fixa, em loop;</item>
    /// <item>Desligado.</item>
    /// </list>
    /// Só vale na partida; o menu sempre toca a música dele. Músicas trancadas (<see cref="RadioUnlock"/>) aparecem mas não
    /// tocam; a liberação sai das estatísticas, então quem já tem o título ganha a música na hora. Quem toca é o
    /// <see cref="MatchRadio"/>.
    /// </summary>
    public static class Radio
    {
        /// <summary>Valor gravado para "Desligado"; vazio = Rádio.</summary>
        public const string Off = "off";
        /// <summary>Legado: a Lista antiga. Lida como Rádio em sequência (ver <see cref="Choice"/>).</summary>
        public const string LegacyList = "list";
        public const int MinPlays = 1;
        public const int MaxPlays = 5;
        public const int DefaultPlays = 2;

        private static RadioPlaylist playlist;
        private static bool loaded;

        public static IReadOnlyList<RadioTrack> Tracks
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    playlist = Resources.Load<RadioPlaylist>(RadioPlaylist.ResourcePath);
                }
                return playlist != null ? playlist.tracks : (IReadOnlyList<RadioTrack>)System.Array.Empty<RadioTrack>();
            }
        }

        /// <summary>Para os testes trocarem a lista.</summary>
        public static void SetPlaylistForTests(RadioPlaylist list)
        {
            playlist = list;
            loaded = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            playlist = null;
            loaded = false;
        }

        private static SaveData.SettingsData Settings => GameSave.Data.settings;

        /// <summary>"" = Rádio, <see cref="Off"/> = Desligado, senão o id da música fixa. A Lista antiga vira Rádio em sequência.</summary>
        public static string Choice
        {
            get
            {
                var settings = Settings;
                if (settings.radio == LegacyList)
                {
                    settings.radio = string.Empty;
                    settings.radioSequence = true;
                    GameSave.WriteOnly("Rádio: Lista antiga virou Rádio em sequência");
                }
                return settings.radio ?? string.Empty;
            }
            set => Settings.radio = value ?? string.Empty;
        }

        public static bool IsOff => Choice == Off;
        /// <summary>Tocando a Rádio (a lista do jogador).</summary>
        public static bool IsRadio => string.IsNullOrEmpty(Choice);

        /// <summary>Rádio na ordem da lista (verdadeiro) ou sorteada (falso).</summary>
        public static bool Sequence
        {
            get
            {
                _ = Choice; // converte a Lista antiga
                return Settings.radioSequence;
            }
            set => Settings.radioSequence = value;
        }

        public static bool IsUnlocked(RadioTrack track)
        {
            if (track == null) return false;
            var stats = GameSave.Data.stats.total;
            return track.unlock switch
            {
                RadioUnlock.TournamentTitle => stats.tournamentTitles > 0,
                RadioUnlock.LeagueTitle => stats.leagueTitles > 0,
                _ => true
            };
        }

        public static RadioTrack Find(string id)
        {
            foreach (var track in Tracks)
                if (track != null && track.id == id) return track;
            return null;
        }

        /// <summary>Nome da música no idioma do jogo.</summary>
        public static string NameOf(RadioTrack track) => track == null ? string.Empty : Txt.Get(track.displayName);

        /// <summary>O que liberar uma música trancada pede ("Ganhe um torneio").</summary>
        public static string UnlockHint(RadioTrack track) => track?.unlock switch
        {
            RadioUnlock.TournamentTitle => Txt.Get("Ganhe um torneio para liberar"),
            RadioUnlock.LeagueTitle => Txt.Get("Ganhe uma liga para liberar"),
            _ => string.Empty
        };

        private static bool CanPlay(RadioTrack track) => track != null && track.cue != null && IsUnlocked(track);

        // ---- Lista da Rádio ----

        /// <summary>
        /// A lista da Rádio na ordem do jogador, já completa: músicas novas entram no fim (marcadas), as que saíram do jogo
        /// somem. Mexer nela muda o save (gravar com <see cref="GameSave.Save"/>).
        /// </summary>
        public static List<SaveData.RadioSlot> Slots()
        {
            var list = Settings.radioList ??= new List<SaveData.RadioSlot>();
            list.RemoveAll(slot => slot == null || Find(slot.id) == null);
            var seen = new HashSet<string>();
            list.RemoveAll(slot => !seen.Add(slot.id));
            foreach (var track in Tracks)
                if (track != null && !string.IsNullOrEmpty(track.id) && !seen.Contains(track.id))
                {
                    list.Add(new SaveData.RadioSlot { id = track.id });
                    seen.Add(track.id);
                }
            foreach (var slot in list) slot.plays = Mathf.Clamp(slot.plays, MinPlays, MaxPlays);
            return list;
        }

        private static SaveData.RadioSlot SlotOf(string id)
        {
            foreach (var slot in Slots())
                if (slot.id == id) return slot;
            return null;
        }

        /// <summary>Vezes que a música toca na Rádio antes de passar para a próxima.</summary>
        public static int PlaysOf(RadioTrack track)
        {
            var slot = track != null ? SlotOf(track.id) : null;
            return slot != null ? slot.plays : DefaultPlays;
        }

        /// <summary>Muda as vezes (1 a 5, dando a volta).</summary>
        public static void StepPlays(string id, int step)
        {
            var slot = SlotOf(id);
            if (slot == null) return;
            int count = MaxPlays - MinPlays + 1;
            slot.plays = MinPlays + ((slot.plays - MinPlays + step) % count + count) % count;
        }

        /// <summary>Marcada e liberada: toca na Rádio.</summary>
        public static bool IsOn(RadioTrack track)
        {
            var slot = track != null ? SlotOf(track.id) : null;
            return slot != null && slot.on && CanPlay(track);
        }

        /// <summary>
        /// Marca ou desmarca. Desmarcar a última liberada que estava marcada não vale (a Rádio sempre tem uma música):
        /// devolve falso.
        /// </summary>
        public static bool SetOn(string id, bool on)
        {
            var slot = SlotOf(id);
            if (slot == null) return false;
            if (!on && slot.on && OnTracks().Count <= 1 && IsOn(Find(id))) return false;
            slot.on = on;
            return true;
        }

        /// <summary>Sobe (-1) ou desce (+1) a música na ordem.</summary>
        public static void Move(string id, int direction)
        {
            var list = Slots();
            int index = list.FindIndex(slot => slot.id == id);
            int target = index + direction;
            if (index < 0 || target < 0 || target >= list.Count) return;
            (list[index], list[target]) = (list[target], list[index]);
        }

        /// <summary>As músicas que a Rádio toca, na ordem da lista. Sem nenhuma marcada e liberada, todas as liberadas.</summary>
        private static List<RadioTrack> OnTracks()
        {
            var list = new List<RadioTrack>();
            foreach (var slot in Slots())
            {
                var track = Find(slot.id);
                if (slot.on && CanPlay(track)) list.Add(track);
            }
            return list;
        }

        private static List<RadioTrack> RadioTracks()
        {
            var list = OnTracks();
            if (list.Count > 0) return list;
            foreach (var track in Tracks)
                if (CanPlay(track)) list.Add(track);
            return list;
        }

        // ---- O que tocar ----

        /// <summary>
        /// A música que deve tocar ao começar: a fixa (se liberada; senão vale a Rádio), na Rádio a primeira da lista (Em
        /// sequência) ou uma sorteada diferente da atual quando dá (Aleatória), ou nenhuma (Desligado ou sem músicas).
        /// </summary>
        public static RadioTrack Pick(RadioTrack current = null)
        {
            if (IsOff) return null;
            if (!IsRadio)
            {
                var fixedTrack = Find(Choice);
                if (CanPlay(fixedTrack)) return fixedTrack;
            }
            var options = RadioTracks();
            if (options.Count == 0) return null;
            if (Sequence) return options[0];
            if (options.Count > 1 && current != null) options.Remove(current);
            return options[Random.Range(0, options.Count)];
        }

        /// <summary>
        /// "Próxima" na pausa e a troca da Rádio quando a música termina as vezes dela: Aleatória sorteia outra, Em sequência
        /// vai para a próxima da lista; com música fixa passa para a próxima liberada e ela vira a escolha (gravada).
        /// Desligado: nada.
        /// </summary>
        public static RadioTrack Next(RadioTrack current)
        {
            if (IsOff) return null;
            if (IsRadio || !CanPlay(Find(Choice)))
            {
                if (!Sequence) return Pick(current);
                var options = RadioTracks();
                if (options.Count == 0) return null;
                int index = options.IndexOf(current);
                return options[(index + 1) % options.Count];
            }
            var tracks = Tracks;
            int start = IndexOf(current ?? Find(Choice));
            for (int k = 1; k <= tracks.Count; k++)
            {
                var track = tracks[((start + k) % tracks.Count + tracks.Count) % tracks.Count];
                if (!CanPlay(track)) continue;
                Choice = track.id;
                return track;
            }
            return current;
        }

        private static int IndexOf(RadioTrack track)
        {
            var tracks = Tracks;
            for (int i = 0; i < tracks.Count; i++)
                if (tracks[i] == track) return i;
            return -1;
        }

        // ---- Seletor "Músicas" das Configurações: Rádio, as músicas (trancadas também, para o jogador saber que existem), Desligado ----

        /// <summary>Opções do seletor, na ordem: "" (Rádio), ids das músicas, <see cref="Off"/>.</summary>
        public static List<string> Options()
        {
            var options = new List<string> { string.Empty };
            foreach (var track in Tracks)
                if (track != null && !string.IsNullOrEmpty(track.id)) options.Add(track.id);
            options.Add(Off);
            return options;
        }

        /// <summary>Texto de uma opção do seletor.</summary>
        public static string OptionLabel(string option)
        {
            if (string.IsNullOrEmpty(option)) return Txt.Get("Rádio");
            if (option == Off) return Txt.Get("Desligado");
            return NameOf(Find(option));
        }

        /// <summary>Opção do seletor que é uma música trancada.</summary>
        public static bool IsLockedOption(string option)
        {
            var track = Find(option);
            return track != null && !IsUnlocked(track);
        }

        /// <summary>Músicas que um título recém-ganho libera (para avisar no fim do torneio/liga).</summary>
        public static List<RadioTrack> UnlockedBy(RadioUnlock unlock)
        {
            var list = new List<RadioTrack>();
            foreach (var track in Tracks)
                if (track != null && track.unlock == unlock) list.Add(track);
            return list;
        }
    }
}
