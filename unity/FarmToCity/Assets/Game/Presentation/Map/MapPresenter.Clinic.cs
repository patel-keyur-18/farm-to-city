using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// The village clinic and the doctor's quarters on their plots (spec 023 §3.1, US-148), as the school: the empty plot, the site while
    /// it is built, then the building facing the camera with its gate on the main street.
    /// </summary>
    public sealed partial class MapPresenter
    {
        private int _clinicStage = -1, _quartersStage = -1, _secondaryStage = -1;
        private readonly int[] _stationStage = { -1, -1 };
        private readonly int[] _civicStage = { -1, -1, -1 };
        private static readonly string[] CivicBuilt = { "village_watchman_e", "village_hall_e", "village_playground_e" };
        private readonly int[] _utilityStage = { -1, -1, -1, -1, -1, -1, -1 };
        private static readonly string[] UtilityIds = { "tower", "generator", "grid", "drains", "collection", "treatment", "sewage" };
        private static readonly string[] CivicPlot = { "place_watchman_plot", "place_hall_plot", "place_playground_plot" };

        private void RefreshClinic(MapVm map)
        {
            if (map.ClinicTile >= 0 && map.ClinicStage != _clinicStage && _places.TryGetValue(map.ClinicTile, out SpriteRenderer c))
            {
                _clinicStage = map.ClinicStage;
                c.sprite = SpriteBank.Rendered(map.ClinicStage == 2 ? "village_clinic_e" : map.ClinicStage == 1 ? "village_clinic_building_e" : "place_clinic_plot");
            }
            if (map.QuartersTile >= 0 && map.QuartersStage != _quartersStage && _places.TryGetValue(map.QuartersTile, out SpriteRenderer q))
            {
                _quartersStage = map.QuartersStage;
                q.sprite = SpriteBank.Rendered(map.QuartersStage == 2 ? "village_quarters_e" : map.QuartersStage == 1 ? "village_quarters_building_e" : "place_quarters_plot");
            }
            if (map.SecondaryTile >= 0 && map.SecondaryStage != _secondaryStage) // the secondary school on the spare plot (spec 036 §3.6): the plot's sign, the site, the school
            {
                _secondaryStage = map.SecondaryStage;
                string name = map.SecondaryStage == 2 ? "village_secondary_e" : map.SecondaryStage == 1 ? "village_secondary_building_e" : "place_secondary_plot";
                if (_places.TryGetValue(map.SecondaryTile, out SpriteRenderer sp)) sp.sprite = SpriteBank.Rendered(name);
                else
                {
                    Vector3 pos = TileCentre(map.SecondaryTile);
                    _places[map.SecondaryTile] = NewRenderer(name, SpriteBank.Rendered(name), pos, Order(map.SecondaryTile, _width, 45, 0f));
                }
            }
            for (int i = 0; i < 2; i++) // the police and fire stations (spec 043 §3.1): from the Town the plot, the site, the station
                if (map.StationTile[i] >= 0 && map.StationStage[i] != _stationStage[i])
                {
                    _stationStage[i] = map.StationStage[i];
                    string id = i == 0 ? "police" : "fire", name = map.StationStage[i] == 2 ? "village_" + id + "_e" : map.StationStage[i] == 1 ? "village_" + id + "_building_e" : "place_" + id + "_plot";
                    if (_places.TryGetValue(map.StationTile[i], out SpriteRenderer st)) st.sprite = SpriteBank.Rendered(name);
                    else _places[map.StationTile[i]] = NewRenderer(name, SpriteBank.Rendered(name), TileCentre(map.StationTile[i]), Order(map.StationTile[i], _width, 45, 0f));
                }
            for (int i = 0; i < _civicStage.Length; i++) // the civic buildings (spec 023 §3.7): the plot, then the building
                if (map.CivicTile[i] >= 0 && map.CivicStage[i] != _civicStage[i] && _places.TryGetValue(map.CivicTile[i], out SpriteRenderer p))
                {
                    _civicStage[i] = map.CivicStage[i];
                    p.sprite = SpriteBank.Rendered(map.CivicStage[i] == 2 ? CivicBuilt[i] : CivicPlot[i]);
                }
            for (int u = 0; u < _utilityStage.Length; u++) // the utilities (spec 025 §3.1): the plot, then what stands; the generator without smoke once the grid came
                if (map.UtilityTile[u] >= 0 && map.UtilityStage[u] != _utilityStage[u])
                {
                    _utilityStage[u] = map.UtilityStage[u];
                    string name = map.UtilityStage[u] == 3 ? "village_generator_off_e" : map.UtilityStage[u] == 2 ? "village_" + UtilityIds[u] + "_e"
                        : map.UtilityStage[u] == 1 ? "village_" + UtilityIds[u] + "_building_e" : "place_" + UtilityIds[u] + "_plot";
                    if (_places.TryGetValue(map.UtilityTile[u], out SpriteRenderer w)) w.sprite = SpriteBank.Rendered(name);
                    else _places[map.UtilityTile[u]] = NewRenderer(name, SpriteBank.Rendered(name), TileCentre(map.UtilityTile[u]), Order(map.UtilityTile[u], _width, 45, 0f)); // the plants' plots show from the Town
                }
        }
    }
}
