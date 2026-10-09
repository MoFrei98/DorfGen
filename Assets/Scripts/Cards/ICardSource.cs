using System.Threading;
using UnityEngine;

namespace DorfGen.Cards
{
    /// <summary>
    /// Liefert das Bild einer Karte als PNG- oder JPG-Bytes. Was daraus ein Sprite
    /// wird, entscheidet <see cref="CardGenerator"/> - eine Quelle muss sich um
    /// Unity-Objekte nicht kuemmern.
    /// </summary>
    public interface ICardSource
    {
        /// <exception cref="CardSourceException">Wenn kein Bild geliefert werden kann.</exception>
        Awaitable<byte[]> LoadAsync(CardType type, CancellationToken cancellationToken);
    }
}
