using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dotfiles
{
    internal static class Terminal
    {
        private static JObject Parse(byte[] bytes)
        {
            if (bytes == null) return new JObject();
            using (var stream = new MemoryStream(bytes))
            using (var text = new StreamReader(stream, new UTF8Encoding(false, true), true))
            using (var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None })
            {
                var root = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                while (reader.Read()) if (reader.TokenType != JsonToken.Comment)
                    throw new JsonReaderException("Unexpected data after the settings object.");
                return root;
            }
        }

        private static JObject Child(JObject parent, string key)
        {
            var value = parent[key];
            if (value == null) return (JObject)(parent[key] = new JObject());
            if (value.Type != JTokenType.Object) throw new InvalidDataException("Expected an object for '" + key + "' in Terminal settings.");
            return (JObject)value;
        }

        private static void Set(JObject target, JObject original, string name, JToken value, bool enable)
        {
            if (enable) target[name] = value;
            else if (JToken.DeepEquals(target[name], value))
            {
                // Leave overrides made by the user after setup alone.
                if (original[name] == null) target.Remove(name);
                else target[name] = original[name].DeepClone();
            }
        }

        // If settings have changed since setup, restore only the fields we own.
        public static byte[] Edit(byte[] current, byte[] original, Features previous, Features selected)
        {
            var appearance = Features.Font | Features.Acrylic;
            if (current == null && (selected & appearance) == 0) return null;
            try
            {
                var root = Parse(current);
                var old = Parse(original);
                var initial = root.DeepClone();
                var profiles = Child(root, "profiles");
                var defaults = Child(profiles, "defaults");
                var originalDefaults = old.SelectToken("profiles.defaults") as JObject ?? new JObject();
                if (((previous | selected) & Features.Font) != 0)
                {
                    var font = Child(defaults, "font");
                    Set(font, originalDefaults["font"] as JObject ?? new JObject(), "face",
                        "JetBrainsMono Nerd Font", selected.HasFlag(Features.Font));
                    if (!font.HasValues && originalDefaults["font"] == null) defaults.Remove("font");
                }
                if (((previous | selected) & Features.Acrylic) != 0)
                {
                    Set(defaults, originalDefaults, "useAcrylic", true, selected.HasFlag(Features.Acrylic));
                    Set(defaults, originalDefaults, "opacity", 85, selected.HasFlag(Features.Acrylic));
                }
                if (!defaults.HasValues && old.SelectToken("profiles.defaults") == null) profiles.Remove("defaults");
                if (!profiles.HasValues && old["profiles"] == null) root.Remove("profiles");
                if (JToken.DeepEquals(initial, root)) return current;
                if (JToken.DeepEquals(old, root)) return original;
                return new UTF8Encoding(false).GetBytes(root.ToString(Formatting.Indented) + Environment.NewLine);
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("Check Windows Terminal settings.json or clear the font and acrylic options. " + ex.Message);
            }
        }
    }
}
