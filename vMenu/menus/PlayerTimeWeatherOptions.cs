using System.Collections.Generic;
using MenuAPI;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;
using static vMenuClient.CommonFunctions;

namespace vMenuClient
{
    public class PlayerTimeWeatherOptions
    {
        // Variables
        private Menu menu;
        private Menu localTimeMenu;
        private Menu localWeatherMenu;

        public MenuCheckboxItem overrideServerTime;
        public MenuCheckboxItem overrideServerWeather;
        public MenuItem timeOptionsButton;
        public MenuItem weatherOptionsButton;
        public MenuSliderItem rainIntensitySlider;

        public MenuCheckboxItem freezeTimeCheckbox;
        public MenuCheckboxItem blackoutCheckbox;

        public bool OverrideTime => overrideServerTime != null && overrideServerTime.Checked;
        public bool OverrideWeather => overrideServerWeather != null && overrideServerWeather.Checked;
        public bool FreezeTime => freezeTimeCheckbox != null && freezeTimeCheckbox.Checked;
        public bool LocalBlackout => blackoutCheckbox != null && blackoutCheckbox.Checked;

        public int LocalHour { get; private set; } = 12;
        public int LocalMinute { get; private set; } = 0;
        public string LocalWeather { get; private set; } = "EXTRASUNNY";
        public float RainIntensity => rainIntensitySlider != null ? rainIntensitySlider.Position / 10f : -1f;

        /// <summary>
        /// Creates the menu.
        /// </summary>
        private void CreateMenu()
        {
            menu = new Menu(Game.Player.Name, "WORLD OPTIONS");
            localTimeMenu = new Menu(Game.Player.Name, "LOCAL TIME OPTIONS");
            localWeatherMenu = new Menu(Game.Player.Name, "LOCAL WEATHER OPTIONS");

            MenuController.AddSubmenu(menu, localTimeMenu);
            MenuController.AddSubmenu(menu, localWeatherMenu);

            overrideServerTime = new MenuCheckboxItem("Override Server Time", "Override the server time with your own local time.", false);
            timeOptionsButton = new MenuItem("Time Options", "Change the time, and edit other time related options.")
            {
                Label = "→→→"
            };

            overrideServerWeather = new MenuCheckboxItem("Override Server Weather", "Override the server weather with your own local weather.", false);
            weatherOptionsButton = new MenuItem("Weather Options", "Change all weather related options here.")
            {
                Label = "→→→"
            };

            rainIntensitySlider = new MenuSliderItem("Rain Intensity", "Set the rain intensity by moving the slider. Only applies while the server weather is overridden.", 0, 10, 5, false);

            MenuController.BindMenuItem(menu, localTimeMenu, timeOptionsButton);
            MenuController.BindMenuItem(menu, localWeatherMenu, weatherOptionsButton);

            RebuildWorldMenu();

            menu.OnCheckboxChange += (_menu, _item, _index, _checked) =>
            {
                if (_item == overrideServerTime || _item == overrideServerWeather)
                {
                    RebuildWorldMenu();
                    if (_item == overrideServerWeather && !_checked)
                    {
                        SetRainLevel(-1.0f);
                        SetArtificialLightsState(EventManager.IsBlackoutEnabled);
                    }
                }
            };

            menu.OnSliderPositionChange += (_menu, _sliderItem, _oldPosition, _newPosition, _itemIndex) =>
            {
                if (_sliderItem == rainIntensitySlider && OverrideWeather)
                {
                    SetRainLevel(_newPosition / 10f);
                }
            };

            CreateLocalTimeMenu();
            CreateLocalWeatherMenu();
        }

        private void RebuildWorldMenu()
        {
            menu.ClearMenuItems();
            menu.AddMenuItem(overrideServerTime);
            if (overrideServerTime.Checked)
            {
                menu.AddMenuItem(timeOptionsButton);
            }
            menu.AddMenuItem(overrideServerWeather);
            if (overrideServerWeather.Checked)
            {
                menu.AddMenuItem(weatherOptionsButton);
            }
            menu.AddMenuItem(rainIntensitySlider);
        }

        private void CreateLocalTimeMenu()
        {
            freezeTimeCheckbox = new MenuCheckboxItem("Freeze Time", "Freezes the time once it has been set or changed.", false);
            var earlymorning = new MenuItem("Early Morning", "Set the time to 06:00.") { Label = "06:00", ItemData = 6 };
            var morning = new MenuItem("Morning", "Set the time to 09:00.") { Label = "09:00", ItemData = 9 };
            var noon = new MenuItem("Noon", "Set the time to 12:00.") { Label = "12:00", ItemData = 12 };
            var earlyafternoon = new MenuItem("Early Afternoon", "Set the time to 15:00.") { Label = "15:00", ItemData = 15 };
            var afternoon = new MenuItem("Afternoon", "Set the time to 18:00.") { Label = "18:00", ItemData = 18 };
            var evening = new MenuItem("Evening", "Set the time to 21:00.") { Label = "21:00", ItemData = 21 };
            var midnight = new MenuItem("Midnight", "Set the time to 00:00.") { Label = "00:00", ItemData = 0 };
            var night = new MenuItem("Night", "Set the time to 03:00.") { Label = "03:00", ItemData = 3 };

            var hours = new List<string>() { "00", "01", "02", "03", "04", "05", "06", "07", "08", "09" };
            var minutes = new List<string>() { "00", "01", "02", "03", "04", "05", "06", "07", "08", "09" };
            for (var i = 10; i < 60; i++)
            {
                if (i < 24)
                {
                    hours.Add(i.ToString());
                }
                minutes.Add(i.ToString());
            }

            var manualHour = new MenuListItem("Set Custom Hour", hours, 0);
            var manualMinute = new MenuListItem("Set Custom Minute", minutes, 0);

            localTimeMenu.AddMenuItem(freezeTimeCheckbox);
            localTimeMenu.AddMenuItem(earlymorning);
            localTimeMenu.AddMenuItem(morning);
            localTimeMenu.AddMenuItem(noon);
            localTimeMenu.AddMenuItem(earlyafternoon);
            localTimeMenu.AddMenuItem(afternoon);
            localTimeMenu.AddMenuItem(evening);
            localTimeMenu.AddMenuItem(midnight);
            localTimeMenu.AddMenuItem(night);
            localTimeMenu.AddMenuItem(manualHour);
            localTimeMenu.AddMenuItem(manualMinute);

            localTimeMenu.OnItemSelect += (sender, item, index) =>
            {
                if (item.ItemData is int hour)
                {
                    LocalHour = hour;
                    LocalMinute = 0;
                    NetworkOverrideClockTime(LocalHour, LocalMinute, 0);
                }
            };

            localTimeMenu.OnListIndexChange += (sender, listItem, oldIndex, newIndex, itemIndex) =>
            {
                if (listItem == manualHour)
                {
                    LocalHour = newIndex;
                }
                else if (listItem == manualMinute)
                {
                    LocalMinute = newIndex;
                }
                NetworkOverrideClockTime(LocalHour, LocalMinute, 0);
            };

            localTimeMenu.OnListItemSelect += (sender, listItem, listIndex, itemIndex) =>
            {
                if (listItem == manualHour)
                {
                    LocalHour = listIndex;
                }
                else if (listItem == manualMinute)
                {
                    LocalMinute = listIndex;
                }
                NetworkOverrideClockTime(LocalHour, LocalMinute, 0);
            };
        }

        private void CreateLocalWeatherMenu()
        {
            blackoutCheckbox = new MenuCheckboxItem("Toggle Blackout", "This disables or enables all lights across the map.", false);
            var extrasunny = new MenuItem("Extra Sunny", "Set the weather to ~y~extra sunny~s~!") { ItemData = "EXTRASUNNY" };
            var clear = new MenuItem("Clear", "Set the weather to ~y~clear~s~!") { ItemData = "CLEAR" };
            var neutral = new MenuItem("Neutral", "Set the weather to ~y~neutral~s~!") { ItemData = "NEUTRAL" };
            var smog = new MenuItem("Smog", "Set the weather to ~y~smog~s~!") { ItemData = "SMOG" };
            var foggy = new MenuItem("Foggy", "Set the weather to ~y~foggy~s~!") { ItemData = "FOGGY" };
            var clouds = new MenuItem("Cloudy", "Set the weather to ~y~clouds~s~!") { ItemData = "CLOUDS" };
            var overcast = new MenuItem("Overcast", "Set the weather to ~y~overcast~s~!") { ItemData = "OVERCAST" };
            var clearing = new MenuItem("Clearing", "Set the weather to ~y~clearing~s~!") { ItemData = "CLEARING" };
            var rain = new MenuItem("Rainy", "Set the weather to ~y~rain~s~!") { ItemData = "RAIN" };
            var thunder = new MenuItem("Thunder", "Set the weather to ~y~thunder~s~!") { ItemData = "THUNDER" };
            var blizzard = new MenuItem("Blizzard", "Set the weather to ~y~blizzard~s~!") { ItemData = "BLIZZARD" };
            var snow = new MenuItem("Snow", "Set the weather to ~y~snow~s~!") { ItemData = "SNOW" };
            var snowlight = new MenuItem("Light Snow", "Set the weather to ~y~light snow~s~!") { ItemData = "SNOWLIGHT" };
            var xmas = new MenuItem("X-MAS Snow", "Set the weather to ~y~x-mas~s~!") { ItemData = "XMAS" };
            var halloween = new MenuItem("Halloween", "Set the weather to ~y~halloween~s~!") { ItemData = "HALLOWEEN" };
            var removeclouds = new MenuItem("Remove All Clouds", "Remove all clouds from the sky!");
            var randomizeclouds = new MenuItem("Randomize Clouds", "Add random clouds to the sky!");

            localWeatherMenu.AddMenuItem(blackoutCheckbox);
            localWeatherMenu.AddMenuItem(extrasunny);
            localWeatherMenu.AddMenuItem(clear);
            localWeatherMenu.AddMenuItem(neutral);
            localWeatherMenu.AddMenuItem(smog);
            localWeatherMenu.AddMenuItem(foggy);
            localWeatherMenu.AddMenuItem(clouds);
            localWeatherMenu.AddMenuItem(overcast);
            localWeatherMenu.AddMenuItem(clearing);
            localWeatherMenu.AddMenuItem(rain);
            localWeatherMenu.AddMenuItem(thunder);
            localWeatherMenu.AddMenuItem(blizzard);
            localWeatherMenu.AddMenuItem(snow);
            localWeatherMenu.AddMenuItem(snowlight);
            localWeatherMenu.AddMenuItem(xmas);
            localWeatherMenu.AddMenuItem(halloween);
            localWeatherMenu.AddMenuItem(removeclouds);
            localWeatherMenu.AddMenuItem(randomizeclouds);

            localWeatherMenu.OnCheckboxChange += (sender, item, index, _checked) =>
            {
                if (item == blackoutCheckbox && OverrideWeather)
                {
                    SetArtificialLightsState(_checked);
                    SetArtificialLightsStateAffectsVehicles(false);
                }
            };

            localWeatherMenu.OnItemSelect += (sender, item, index) =>
            {
                if (item == removeclouds)
                {
                    ModifyClouds(true);
                }
                else if (item == randomizeclouds)
                {
                    ModifyClouds(false);
                }
                else if (item.ItemData is string weatherType)
                {
                    LocalWeather = weatherType;
                    ClearOverrideWeather();
                    ClearWeatherTypePersist();
                    SetWeatherTypeOverTime(LocalWeather, 0.0f);
                    SetWeatherTypePersist(LocalWeather);
                    SetWeatherTypeNow(LocalWeather);
                    SetWeatherTypeNowPersist(LocalWeather);
                }
            };
        }

        /// <summary>
        /// Create the menu if it doesn't exist, and then returns it.
        /// </summary>
        /// <returns>The Menu</returns>
        public Menu GetMenu()
        {
            if (menu == null)
            {
                CreateMenu();
            }
            return menu;
        }
    }
}
