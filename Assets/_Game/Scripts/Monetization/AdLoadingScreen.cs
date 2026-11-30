using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FutebolDeBotao
{
    /// <summary>
    /// "Carregando anúncio..." por cima de tudo enquanto o anúncio de tela cheia abre (no Android leva de meio a dois
    /// segundos, e o jogo parecia travado). Bloqueia toques e para os menus até o anúncio fechar ou falhar.
    /// <see cref="Ads"/> liga antes de pedir o anúncio e desliga quando ele termina.
    /// </summary>
    public sealed class AdLoadingScreen : MonoBehaviour
    {
        /// <summary>Acima das janelas (700) e abaixo do anúncio de teste (900).</summary>
        private const int SortingOrder = 850;

        private static AdLoadingScreen open;
        private List<MenuNavigator> paused = new();

        public static void Show()
        {
            if (open != null) return;
            var go = new GameObject("Carregando anúncio", typeof(RectTransform));
            DontDestroyOnLoad(go);
            open = go.AddComponent<AdLoadingScreen>();
            var root = OverlayUi.CreateCanvas(go, SortingOrder);
            OverlayUi.CreateText(root, "Texto", Txt.Get("Carregando anúncio..."), 36, FontStyle.Bold, Color.white,
                Vector2.zero, new Vector2(680f, 100f));
            open.paused = OverlayUi.PauseNavigators(go);
        }

        public static void Hide()
        {
            if (open == null) return;
            OverlayUi.ResumeNavigators(open.paused);
            Destroy(open.gameObject);
            open = null;
        }

        /// <summary>Roda <paramref name="action"/> depois de <paramref name="seconds"/> (tempo real), com a tela à mostra;
        /// sem a tela, na hora. O anúncio de teste usa para imitar a demora do Android.</summary>
        public static void After(float seconds, Action action)
        {
            if (open == null) action?.Invoke();
            else open.StartCoroutine(open.Wait(seconds, action));
        }

        private IEnumerator Wait(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action?.Invoke();
        }

        private void OnDestroy()
        {
            if (open == this) open = null;
        }
    }
}
