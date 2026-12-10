using UnityEngine;

namespace LastFrontier.Player
{
    /// <summary>
    /// Cualquier objeto del mundo con el que el jugador puede interactuar
    /// (recursos, puertas, documentos, estructuras...).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Texto del botón, p. ej. "Recoger Madera".</summary>
        string InteractionPrompt { get; }

        /// <summary>Punto usado para medir distancia y orientar al jugador.</summary>
        Transform InteractionPoint { get; }

        bool CanInteract(PlayerInteraction interactor);

        void Interact(PlayerInteraction interactor);
    }
}
