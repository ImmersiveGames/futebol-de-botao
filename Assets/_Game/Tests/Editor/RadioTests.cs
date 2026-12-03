using Immersive.Audio.Authoring;
using NUnit.Framework;
using UnityEngine;

namespace FutebolDeBotao.Tests
{
    /// <summary>Músicas da partida: Rádio (aleatória, sequência, vezes, marcadas), fixa, Desligado, trancadas e liberação pelos títulos. Save e lista de mentira.</summary>
    public class RadioTests
    {
        private RadioPlaylist playlist;

        [SetUp]
        public void SetUp()
        {
            playlist = ScriptableObject.CreateInstance<RadioPlaylist>();
            playlist.tracks.Add(Track("batucada", RadioUnlock.Free));
            playlist.tracks.Add(Track("rock", RadioUnlock.LeagueTitle));
            playlist.tracks.Add(Track("funk", RadioUnlock.Free));
            playlist.tracks.Add(Track("frevo", RadioUnlock.TournamentTitle));
            Radio.SetPlaylistForTests(playlist);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var track in playlist.tracks) Object.DestroyImmediate(track.cue);
            Object.DestroyImmediate(playlist);
            Radio.SetPlaylistForTests(Resources.Load<RadioPlaylist>(RadioPlaylist.ResourcePath));
        }

        private static RadioTrack Track(string id, RadioUnlock unlock) => new()
        {
            id = id, displayName = id, unlock = unlock, cue = ScriptableObject.CreateInstance<AudioBgmCueAsset>()
        };

        [Test]
        public void SaveNovo_ERadioAleatoria_ESoSorteiaLiberadas()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                Assert.IsTrue(Radio.IsRadio);
                Assert.IsFalse(Radio.Sequence);
                for (int i = 0; i < 50; i++)
                {
                    var id = Radio.Pick().id;
                    Assert.That(id, Is.EqualTo("batucada").Or.EqualTo("funk"));
                }
            }
        }

        [Test]
        public void Aleatoria_NaoRepeteAAtual()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                var batucada = Radio.Find("batucada");
                for (int i = 0; i < 20; i++) Assert.AreEqual("funk", Radio.Pick(batucada).id);
            }
        }

        [Test]
        public void Desligado_NaoToca()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                Radio.Choice = Radio.Off;
                Assert.IsNull(Radio.Pick());
                Assert.IsNull(Radio.Next(null));
            }
        }

        [Test]
        public void Titulos_LiberamFrevoERock()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                Assert.IsTrue(Radio.IsLockedOption("frevo"));
                Assert.IsTrue(Radio.IsLockedOption("rock"));
                GameSave.Data.stats.total.tournamentTitles = 1;
                Assert.IsFalse(Radio.IsLockedOption("frevo"));
                Assert.IsTrue(Radio.IsLockedOption("rock"));
                GameSave.Data.stats.total.leagueTitles = 1;
                Assert.IsFalse(Radio.IsLockedOption("rock"));
            }
        }

        [Test]
        public void Fixa_Trancada_CaiNaRadio()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                Radio.Choice = "frevo";
                Assert.That(Radio.Pick().id, Is.EqualTo("batucada").Or.EqualTo("funk"));
                GameSave.Data.stats.total.tournamentTitles = 1;
                Assert.AreEqual("frevo", Radio.Pick().id);
            }
        }

        [Test]
        public void Proxima_ComFixa_PulaTrancadasEGravaAEscolha()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                Radio.Choice = "batucada";
                var next = Radio.Next(Radio.Find("batucada"));
                Assert.AreEqual("funk", next.id);
                Assert.AreEqual("funk", Radio.Choice);
                Assert.AreEqual("batucada", Radio.Next(next).id);
            }
        }

        [Test]
        public void Sequencia_VaiNaOrdemDaLista_PulandoTrancadasEDesmarcadas()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                GameSave.Data.stats.total.tournamentTitles = 1; // frevo liberado
                Radio.Sequence = true;
                Radio.Move("frevo", -1); // batucada, rock, frevo, funk
                Assert.AreEqual("batucada", Radio.Pick().id);
                Assert.AreEqual("frevo", Radio.Next(Radio.Find("batucada")).id);
                Assert.AreEqual("funk", Radio.Next(Radio.Find("frevo")).id);
                Assert.AreEqual("batucada", Radio.Next(Radio.Find("funk")).id);
                Assert.IsTrue(Radio.SetOn("frevo", false));
                Assert.AreEqual("funk", Radio.Next(Radio.Find("batucada")).id);
                Assert.IsTrue(Radio.IsRadio);
            }
        }

        [Test]
        public void UltimaMarcada_NaoDesmarca()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                Assert.IsTrue(Radio.SetOn("batucada", false));
                Assert.IsFalse(Radio.SetOn("funk", false));
                Assert.IsTrue(Radio.IsOn(Radio.Find("funk")));
                for (int i = 0; i < 10; i++) Assert.AreEqual("funk", Radio.Pick().id);
            }
        }

        [Test]
        public void Vezes_DeUmACinco_DandoAVolta()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                var funk = Radio.Find("funk");
                Assert.AreEqual(Radio.DefaultPlays, Radio.PlaysOf(funk));
                for (int i = 0; i < 3; i++) Radio.StepPlays("funk", 1);
                Assert.AreEqual(5, Radio.PlaysOf(funk));
                Radio.StepPlays("funk", 1);
                Assert.AreEqual(1, Radio.PlaysOf(funk));
                Radio.StepPlays("funk", -1);
                Assert.AreEqual(5, Radio.PlaysOf(funk));
            }
        }

        [Test]
        public void ListaAntiga_ViraRadioEmSequencia()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                GameSave.Data.settings.radio = Radio.LegacyList;
                Assert.IsTrue(Radio.IsRadio);
                Assert.IsTrue(Radio.Sequence);
            }
        }

        [Test]
        public void Seletor_RadioMusicasDesligado()
        {
            using (SaveSandbox.Use(new SaveData()))
            {
                CollectionAssert.AreEqual(new[] { "", "batucada", "rock", "funk", "frevo", Radio.Off }, Radio.Options());
            }
        }
    }
}
