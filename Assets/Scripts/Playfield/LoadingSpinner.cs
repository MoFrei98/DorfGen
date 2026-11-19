using UnityEngine;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Ladekreis auf einer Wabe, solange ihre Karte erzeugt wird (GDD Abschnitt 5:
    /// "Waehrend der Generierung zeigt das Feld einen Ladezustand"). Der Bogen dreht
    /// sich ueber dem stehenden Ring.
    /// </summary>
    /// <remarks>
    /// Erscheint erst nach einem kurzen Moment: Vorgenerierte Karten sind fast
    /// sofort da, der Kreis wuerde sonst nur aufblitzen. Dreht mit der echten Zeit
    /// weiter, auch waehrend der Pause - der Server rechnet ja weiter.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class LoadingSpinner : MonoBehaviour
    {
        [SerializeField] Transform arc;
        [SerializeField] SpriteRenderer[] renderers;
        [SerializeField] float degreesPerSecond = 300f;
        [SerializeField, Min(0f)] float showDelay = 0.15f;

        float showAt;
        bool visible;

        void OnEnable()
        {
            showAt = Time.unscaledTime + showDelay;
            SetVisible(false);
        }

        void Update()
        {
            if (!visible && Time.unscaledTime >= showAt)
                SetVisible(true);

            arc.Rotate(0f, 0f, -degreesPerSecond * Time.unscaledDeltaTime);
        }

        void SetVisible(bool show)
        {
            visible = show;
            foreach (var spriteRenderer in renderers)
                spriteRenderer.enabled = show;
        }
    }
}
