using System;
using System.Collections.Generic;
using System.Drawing;

namespace AnimationHub
{
    public enum BodyShape
    {
        Pill,
        Blob,
        Blocky,
        Bot,
        Cloud
    }

    public enum AccessoryType
    {
        None,
        RedCap,
        BlueSpikes,
        SpartanVisor,
        HeroTunicHat,
        CyberVisor,
        Crown,
        Headphones,
        NinjaBand,
        SpaceVisor,
        CatEars,
        BunnyEars,
        Halo,
        Shades,
        KnightPlume,
        TentacleHair,
        TrainerCap,
        PhantomMask,
        BountyHelmet,
        GlitchAura
    }

    public class Skin
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Tag { get; set; }
        public Color Primary { get; set; }
        public Color Secondary { get; set; }
        public Color Accent { get; set; }
        public Color LimbColor { get; set; }
        public Color Glow { get; set; }
        public BodyShape Shape { get; set; }
        public AccessoryType Accessory { get; set; }

        public Skin Clone(string newId, string newName)
        {
            return new Skin
            {
                Id = newId,
                Name = newName,
                Tag = "Custom",
                Primary = Primary,
                Secondary = Secondary,
                Accent = Accent,
                LimbColor = LimbColor,
                Glow = Glow,
                Shape = Shape,
                Accessory = Accessory
            };
        }
    }

    public class StageTheme
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public Color Top { get; set; }
        public Color Mid { get; set; }
        public Color Bottom { get; set; }
        public Color Light1 { get; set; }
        public Color Light2 { get; set; }
        public Color Light3 { get; set; }
    }

    public static class SkinCatalog
    {
        private static Color Hex(string hex)
        {
            return ColorTranslator.FromHtml(hex);
        }

        public static List<Skin> CreateDefaultSkins()
        {
            return new List<Skin>
            {
                new Skin { Id = "plumber-hero", Name = "Plumber Hero", Tag = "Platformer", Primary = Hex("#E63946"), Secondary = Hex("#2563EB"), Accent = Hex("#FFD166"), LimbColor = Hex("#1D4ED8"), Glow = Hex("#FF5964"), Shape = BodyShape.Pill, Accessory = AccessoryType.RedCap },
                new Skin { Id = "blue-speedster", Name = "Blue Speedster", Tag = "Speed", Primary = Hex("#1D7AFC"), Secondary = Hex("#00D4FF"), Accent = Hex("#FFE066"), LimbColor = Hex("#EF233C"), Glow = Hex("#00D4FF"), Shape = BodyShape.Pill, Accessory = AccessoryType.BlueSpikes },
                new Skin { Id = "blocky-crafter", Name = "Blocky Crafter", Tag = "Sandbox", Primary = Hex("#00B4D8"), Secondary = Hex("#3A5A98"), Accent = Hex("#90E0EF"), LimbColor = Hex("#48CAE4"), Glow = Hex("#48CAE4"), Shape = BodyShape.Blocky, Accessory = AccessoryType.None },
                new Skin { Id = "master-spartan", Name = "Master Spartan", Tag = "Sci-Fi", Primary = Hex("#4D7C0F"), Secondary = Hex("#365314"), Accent = Hex("#F59E0B"), LimbColor = Hex("#65A30D"), Glow = Hex("#F59E0B"), Shape = BodyShape.Bot, Accessory = AccessoryType.SpartanVisor },
                new Skin { Id = "hylian-hero", Name = "Hylian Hero", Tag = "Adventure", Primary = Hex("#22C55E"), Secondary = Hex("#15803D"), Accent = Hex("#FACC15"), LimbColor = Hex("#4ADE80"), Glow = Hex("#4ADE80"), Shape = BodyShape.Pill, Accessory = AccessoryType.HeroTunicHat },
                new Skin { Id = "star-puffball", Name = "Star Puffball", Tag = "Classic", Primary = Hex("#FF85C0"), Secondary = Hex("#FF5C9E"), Accent = Hex("#FFE066"), LimbColor = Hex("#E11D48"), Glow = Hex("#FF85C0"), Shape = BodyShape.Blob, Accessory = AccessoryType.Halo },
                new Skin { Id = "space-crewmate", Name = "Space Crewmate", Tag = "Party", Primary = Hex("#EF4444"), Secondary = Hex("#B91C1C"), Accent = Hex("#7DD3FC"), LimbColor = Hex("#DC2626"), Glow = Hex("#FF6B6B"), Shape = BodyShape.Pill, Accessory = AccessoryType.SpaceVisor },
                new Skin { Id = "squid-inkling", Name = "Squid Inkling", Tag = "Shooter", Primary = Hex("#FF6B00"), Secondary = Hex("#FF2E93"), Accent = Hex("#FFE600"), LimbColor = Hex("#FF8800"), Glow = Hex("#FF6B00"), Shape = BodyShape.Pill, Accessory = AccessoryType.TentacleHair },
                new Skin { Id = "monster-tamer", Name = "Monster Tamer", Tag = "RPG", Primary = Hex("#EF233C"), Secondary = Hex("#3B82F6"), Accent = Hex("#FACC15"), LimbColor = Hex("#2563EB"), Glow = Hex("#FACC15"), Shape = BodyShape.Pill, Accessory = AccessoryType.TrainerCap },
                new Skin { Id = "cyber-merc", Name = "Cyber Merc", Tag = "Futuristic", Primary = Hex("#FACC15"), Secondary = Hex("#0EA5E9"), Accent = Hex("#00F5D4"), LimbColor = Hex("#38BDF8"), Glow = Hex("#00F5D4"), Shape = BodyShape.Bot, Accessory = AccessoryType.CyberVisor },
                new Skin { Id = "phantom-thief", Name = "Phantom Thief", Tag = "Stylish", Primary = Hex("#1E293B"), Secondary = Hex("#E11D48"), Accent = Hex("#F8FAFC"), LimbColor = Hex("#F43F5E"), Glow = Hex("#FB7185"), Shape = BodyShape.Pill, Accessory = AccessoryType.PhantomMask },
                new Skin { Id = "bounty-hunter", Name = "Bounty Hunter", Tag = "Metroid", Primary = Hex("#F97316"), Secondary = Hex("#DC2626"), Accent = Hex("#22C55E"), LimbColor = Hex("#EA580C"), Glow = Hex("#22C55E"), Shape = BodyShape.Bot, Accessory = AccessoryType.BountyHelmet },
                new Skin { Id = "shadow-ninja", Name = "Shadow Ninja", Tag = "Stealth", Primary = Hex("#4C1D95"), Secondary = Hex("#1E1B4B"), Accent = Hex("#38BDF8"), LimbColor = Hex("#6D28D9"), Glow = Hex("#38BDF8"), Shape = BodyShape.Pill, Accessory = AccessoryType.NinjaBand },
                new Skin { Id = "royale-dancer", Name = "Royale Dancer", Tag = "Battle", Primary = Hex("#8B5CF6"), Secondary = Hex("#EC4899"), Accent = Hex("#22D3EE"), LimbColor = Hex("#A855F7"), Glow = Hex("#EC4899"), Shape = BodyShape.Pill, Accessory = AccessoryType.Headphones },
                new Skin { Id = "royal-knight", Name = "Royal Knight", Tag = "Fantasy", Primary = Hex("#6366F1"), Secondary = Hex("#312E81"), Accent = Hex("#FBBF24"), LimbColor = Hex("#818CF8"), Glow = Hex("#818CF8"), Shape = BodyShape.Bot, Accessory = AccessoryType.KnightPlume },
                new Skin { Id = "arcade-chomp", Name = "Arcade Chomp", Tag = "Retro", Primary = Hex("#FFE135"), Secondary = Hex("#FF9F1C"), Accent = Hex("#FFFFFF"), LimbColor = Hex("#FFD60A"), Glow = Hex("#FFE135"), Shape = BodyShape.Blob, Accessory = AccessoryType.Shades },
                new Skin { Id = "neon-cat", Name = "Neon Kitty", Tag = "Arcade", Primary = Hex("#C084FC"), Secondary = Hex("#F472B6"), Accent = Hex("#5CE1E6"), LimbColor = Hex("#A855F7"), Glow = Hex("#F472B6"), Shape = BodyShape.Pill, Accessory = AccessoryType.CatEars },
                new Skin { Id = "pop-bunny", Name = "Pop Bunny", Tag = "Rhythm", Primary = Hex("#FB7185"), Secondary = Hex("#A78BFA"), Accent = Hex("#FFF1F2"), LimbColor = Hex("#F472B6"), Glow = Hex("#FB7185"), Shape = BodyShape.Pill, Accessory = AccessoryType.BunnyEars },
                new Skin { Id = "cloud-slime", Name = "Cloud Boss", Tag = "RPG", Primary = Hex("#60A5FA"), Secondary = Hex("#A5F3FC"), Accent = Hex("#FFFFFF"), LimbColor = Hex("#38BDF8"), Glow = Hex("#7DD3FC"), Shape = BodyShape.Cloud, Accessory = AccessoryType.Crown },
                new Skin { Id = "boss-glitch", Name = "Boss Glitch", Tag = "Secret", Primary = Hex("#FF007F"), Secondary = Hex("#00F0FF"), Accent = Hex("#FFE600"), LimbColor = Hex("#FF2A85"), Glow = Hex("#00F0FF"), Shape = BodyShape.Blocky, Accessory = AccessoryType.GlitchAura }
            };
        }

        public static List<StageTheme> CreateThemes()
        {
            return new List<StageTheme>
            {
                new StageTheme { Id = "neon-club", Name = "Neon Club", Top = Hex("#120B2E"), Mid = Hex("#1C1245"), Bottom = Hex("#0C1026"), Light1 = Hex("#FF5CA8"), Light2 = Hex("#5CE1E6"), Light3 = Hex("#9B6BFF") },
                new StageTheme { Id = "sunset-pop", Name = "Sunset Pop", Top = Hex("#2B103A"), Mid = Hex("#7A2048"), Bottom = Hex("#2A1230"), Light1 = Hex("#FF9F1C"), Light2 = Hex("#FF4D6D"), Light3 = Hex("#FFD166") },
                new StageTheme { Id = "aurora-dream", Name = "Aurora Dream", Top = Hex("#081C2E"), Mid = Hex("#0F3D4C"), Bottom = Hex("#0B132B"), Light1 = Hex("#4EF2B8"), Light2 = Hex("#56CFE1"), Light3 = Hex("#B56BFF") },
                new StageTheme { Id = "arcade-grid", Name = "Arcade Grid", Top = Hex("#050816"), Mid = Hex("#0C1636"), Bottom = Hex("#070A1C"), Light1 = Hex("#00F5D4"), Light2 = Hex("#4361EE"), Light3 = Hex("#F72585") },
                new StageTheme { Id = "pastel-sky", Name = "Pastel Sky", Top = Hex("#312352"), Mid = Hex("#5A3D7A"), Bottom = Hex("#261E45"), Light1 = Hex("#FFB3C6"), Light2 = Hex("#A2D2FF"), Light3 = Hex("#CDB4DB") },
                new StageTheme { Id = "studio-dark", Name = "Clean Studio", Top = Hex("#181C2E"), Mid = Hex("#232946"), Bottom = Hex("#141726"), Light1 = Hex("#E0E7FF"), Light2 = Hex("#94A3B8"), Light3 = Hex("#818CF8") },
                new StageTheme { Id = "lava-stage", Name = "Lava Stage", Top = Hex("#2A0808"), Mid = Hex("#6B1414"), Bottom = Hex("#1A0505"), Light1 = Hex("#FF5400"), Light2 = Hex("#FFBD00"), Light3 = Hex("#FF0054") },
                new StageTheme { Id = "cyber-matrix", Name = "Cyber Matrix", Top = Hex("#041C14"), Mid = Hex("#0A3B2C"), Bottom = Hex("#03120D"), Light1 = Hex("#00FF9D"), Light2 = Hex("#00D4FF"), Light3 = Hex("#A3FF12") }
            };
        }
    }
}
