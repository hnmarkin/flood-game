using System;
using UnityEngine;

namespace FloodGame.Dev.GameState
{
    public sealed class Dev_WaterModifierProvider : MonoBehaviour, IWaterModifierProvider
    {
        private Dev_ModifierController _controller;

        public void Bind(Dev_ModifierController controller)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        }

        public bool TryGetResolvedWaterModifiers(out WaterModifierSnapshot modifiers, out string error)
        {
            modifiers = default;
            if (_controller == null)
            {
                error = "The Water modifier provider is not bound to a Modifier controller.";
                return false;
            }

            if (!_controller.IsInitialized)
            {
                error = "The Modifier controller has not initialized scenario values.";
                return false;
            }

            WaterModifierSnapshot resolved = WaterModifierSnapshot.Defaults();
            resolved.DrainageEfficiency = _controller.GetModifierValue(Dev_ModifierKey.DrainageEfficiency);
            resolved.RainfallRate = _controller.GetModifierValue(Dev_ModifierKey.RainfallRate);
            resolved.AntecedentWetness = _controller.GetModifierValue(Dev_ModifierKey.AntecedentWetness);
            resolved.ExternalWaterLoad = _controller.GetModifierValue(Dev_ModifierKey.ExternalWaterLoad);
            resolved.WindStress = _controller.GetModifierValue(Dev_ModifierKey.WindStress);
            resolved.EventPacing = _controller.GetModifierValue(Dev_ModifierKey.EventPacing);

            if (!resolved.IsValid(out error))
                return false;

            modifiers = resolved;
            return true;
        }
    }
}
