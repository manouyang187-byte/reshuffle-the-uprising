using System;
using PokerKing.Core;
using PokerKing.LobbyScene.Data;
using PokerKing.LobbyScene.Events;
using PokerKing.LobbyScene.Views;
using PokerKing.Models;
using PokerKing.Services.Persistence;

namespace PokerKing.LobbyScene.Controllers
{
    /// <summary>
    /// Track each faction's selection in PlayerModel and PlayerPrefs.
    /// Dispose removes view subscriptions so the lobby cannot retain this controller.
    /// </summary>
    public class CharacterSelectionController : IDisposable
    {
        private readonly CharacterSelectionView _view;
        private readonly PlayerModel _player;
        private readonly IPersistenceService _persistence;

        private int _xIndex;
        private int _rIndex;
        private bool _disposed;

        public CharacterSelectionController(CharacterSelectionView view, PlayerModel player)
        {
            _view = view;
            _player = player;
            _persistence = ServiceLocator.Get<IPersistenceService>();

            _xIndex = ResolveIndex(Faction.Regulator, player?.LastRegulatorCharacterId);
            _rIndex = ResolveIndex(Faction.Liberator, player?.LastLiberatorCharacterId);

            if (_view != null)
            {
                _view.OnXIndexDelta += HandleXShift;
                _view.OnRIndexDelta += HandleRShift;
            }

            Refresh();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_view != null)
            {
                _view.OnXIndexDelta -= HandleXShift;
                _view.OnRIndexDelta -= HandleRShift;
            }
        }

        public CharacterModel CurrentRegulator => CharacterCatalog.Regulators[_xIndex];
        public CharacterModel CurrentLiberator => CharacterCatalog.Liberators[_rIndex];

        // ============== Handlers ==============

        private void HandleXShift(int delta) => Shift(Faction.Regulator, delta);
        private void HandleRShift(int delta) => Shift(Faction.Liberator, delta);

        private int ResolveIndex(Faction f, string id)
        {
            var list = CharacterCatalog.GetByFaction(f);
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return i;
            return 0;
        }

        private void Shift(Faction f, int delta)
        {
            var list = CharacterCatalog.GetByFaction(f);
            if (list.Count == 0) return;
            if (f == Faction.Regulator)
            {
                _xIndex = ((_xIndex + delta) % list.Count + list.Count) % list.Count;
                Persist(Faction.Regulator, list[_xIndex].Id);
            }
            else
            {
                _rIndex = ((_rIndex + delta) % list.Count + list.Count) % list.Count;
                Persist(Faction.Liberator, list[_rIndex].Id);
            }
            Refresh();
        }

        private void Persist(Faction f, string id)
        {
            if (_player != null)
            {
                if (f == Faction.Regulator) _player.LastRegulatorCharacterId = id;
                else _player.LastLiberatorCharacterId = id;
            }
            if (_persistence != null)
            {
                var key = f == Faction.Regulator ? Constants.PrefsLastCharacterX : Constants.PrefsLastCharacterR;
                _persistence.SetString(key, id);
                _persistence.Save();
            }
            EventBus.Publish(new CharacterSelectedEvent { Faction = f, CharacterId = id });
        }

        private void Refresh()
        {
            if (_view == null) return;
            _view.DisplayRegulator(CurrentRegulator);
            _view.DisplayLiberator(CurrentLiberator);
        }
    }
}
