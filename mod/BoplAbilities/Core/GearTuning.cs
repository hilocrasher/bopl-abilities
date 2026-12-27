using System;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using BoplFixedMath;

namespace BoplAbilities.Core
{
    /// <summary>A number in the settings file, right where it is declared: usual value, smallest, largest, and what it means.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class NumberAttribute : Attribute
    {
        internal readonly float Usual, Min, Max;
        internal readonly string About;
        internal NumberAttribute(float usual, float min, float max, string about) { Usual = usual; Min = min; Max = max; About = about; }
    }

    /// <summary>The numbers of the Stark and Military weapons. The class names are the section names in the file.</summary>
    internal static partial class Tuning
    {
        private const string Wait = "Seconds before it can be used again.";

        internal static class SuitUp
        {
            [Number(7.5f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(0.55f, 0.05f, 5f, "Seconds until every piece is on.")] internal static Fix Dress;
            [Number(7f, 0.5f, 60f, "Seconds you keep it on if nothing hits you.")] internal static Fix Lasts;
            [Number(0.45f, 0.05f, 5f, "Seconds you are still safe after it broke.")] internal static Fix Safe;
            [Number(36f, 0f, 200f, "How fast the pieces throw whoever stands close when it breaks.")] internal static Fix Push;
            [Number(4.5f, 0f, 30f, "How far that reaches.")] internal static Fix PushRange;
        }

        internal static class RocketBoots
        {
            [Number(6.5f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(1.35f, 0.2f, 20f, "Seconds of fuel.")] internal static Fix Fuel;
            [Number(27f, 3f, 100f, "How fast you fly. A slime runs at 19.")] internal static Fix Speed;
            [Number(1.3f, 0.2f, 10f, "Half the length of the flame under you.")] internal static Fix Flame;
        }

        internal static class SmartMissiles
        {
            [Number(6f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(0.28f, 0.02f, 5f, "Seconds you have to aim at somebody for each mark.")] internal static Fix MarkTime;
            [Number(34f, 3f, 200f, "How far away you can mark somebody.")] internal static Fix Range;
            [Number(30f, 5f, 150f, "How fast the missiles fly.")] internal static Fix Speed;
            [Number(4.5f, 0f, 30f, "How sharply they turn, in radians a second.")] internal static Fix Turn;
            [Number(0.6f, 0.1f, 5f, "Size of each blast. 1 is a normal grenade.")] internal static Fix ExplosionSize;
        }

        internal static class RocketFist
        {
            [Number(4.2f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(48f, 5f, 200f, "How fast the fist flies.")] internal static Fix Speed;
            [Number(26f, 3f, 200f, "How far it flies.")] internal static Fix Range;
            [Number(0.8f, 0.05f, 5f, "Seconds it carries somebody.")] internal static Fix Carry;
            [Number(40f, 0f, 200f, "How fast it carries them.")] internal static Fix CarrySpeed;
            [Number(30f, 0f, 200f, "How hard it punches platforms and loose things.")] internal static Fix Punch;
        }

        internal static class Unibeam
        {
            [Number(8.5f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(0.95f, 0.05f, 10f, "Seconds it charges.")] internal static Fix WindUp;
            [Number(0.5f, 0.05f, 10f, "Seconds it burns.")] internal static Fix Lasts;
            [Number(1.0f, 0.1f, 10f, "Half the width of the beam.")] internal static Fix Width;
            [Number(45f, 3f, 200f, "How far it reaches.")] internal static Fix Range;
            [Number(0.7f, 0f, 20f, "How fast you can turn it, in radians a second.")] internal static Fix Turn;
            [Number(34f, 0f, 200f, "How hard it pushes you back.")] internal static Fix Recoil;
            [Number(70f, 0f, 500f, "How hard it pushes the platform it hits.")] internal static Fix Push;
        }

        internal static class WristLaser
        {
            [Number(7f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(6.5f, 1f, 60f, "How far the cut reaches.")] internal static Fix Range;
            [Number(0.6f, 0.1f, 5f, "Seconds for one time around.")] internal static Fix Around;
        }

        internal static class NanoBlade
        {
            [Number(6f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(3.3f, 1f, 30f, "How far the blade reaches.")] internal static Fix Reach;
            [Number(0.17f, 0.03f, 2f, "Seconds one slash takes.")] internal static Fix SlashTime;
            [Number(0.4f, 0f, 3f, "Seconds you have to press again for the next slash.")] internal static Fix Window;
            [Number(15f, 0f, 100f, "How far a slash carries you.")] internal static Fix Lunge;
            [Number(46f, 0f, 200f, "How fast knocked back shots fly.")] internal static Fix Return;
        }

        internal static class NanoWall
        {
            [Number(5f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(4.5f, 0.3f, 30f, "Seconds it stands.")] internal static Fix Lasts;
            [Number(3.4f, 0.5f, 20f, "Half the height of the wall. A slime is about 2.7 wide.")] internal static Fix Height;
            [Number(42f, 0f, 200f, "How fast it flies off when you press again.")] internal static Fix Ram;
            [Number(0.5f, 0.05f, 5f, "Seconds it flies then.")] internal static Fix RamTime;
        }

        internal static class ArcReactor
        {
            [Number(9f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(7f, 0.5f, 60f, "Seconds it runs.")] internal static Fix Lasts;
            [Number(7.5f, 1f, 50f, "How close you have to be to get power.")] internal static Fix Range;
            [Number(1.1f, 0f, 20f, "How much faster your abilities get ready there. 1 is twice as fast.")] internal static Fix Power;
            [Number(4.6f, 0f, 50f, "How close enemies can come before it zaps them.")] internal static Fix ZapRange;
            [Number(1.6f, 0.1f, 20f, "Seconds between two zaps.")] internal static Fix ZapEvery;
            [Number(0.5f, 0.05f, 5f, "Seconds until it blows up when you press again.")] internal static Fix Fuse;
            [Number(1.2f, 0.1f, 5f, "Size of that blast. 1 is a normal grenade.")] internal static Fix ExplosionSize;
        }

        internal static class EMP
        {
            [Number(6f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(0.3f, 0.02f, 5f, "Seconds it charges.")] internal static Fix WindUp;
            [Number(15f, 1f, 100f, "How far it reaches.")] internal static Fix Range;
            [Number(44f, 5f, 500f, "How fast the ring grows.")] internal static Fix Speed;
            [Number(3.2f, 0f, 20f, "Seconds until abilities work again.")] internal static Fix Dead;
            [Number(0.6f, 0f, 5f, "Seconds whoever it hits can't move.")] internal static Fix Daze;
        }

        internal static class Tank
        {
            [Number(10f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(5f, 0.5f, 60f, "Seconds you drive it.")] internal static Fix Lasts;
            [Number(15f, 1f, 100f, "How fast it drives. A slime runs at 19.")] internal static Fix Speed;
            [Number(46f, 5f, 200f, "How fast the shell flies.")] internal static Fix ShellSpeed;
            [Number(1.25f, 0.1f, 5f, "Size of its blast. 1 is a normal grenade.")] internal static Fix ExplosionSize;
            [Number(16f, 0f, 100f, "How hard the shot pushes the tank back.")] internal static Fix Recoil;
        }

        internal static class StickyCharge
        {
            [Number(7.5f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(34f, 5f, 200f, "How fast you throw it.")] internal static Fix Speed;
            [Number(6f, 0.5f, 60f, "Seconds until it goes off by itself.")] internal static Fix Fuse;
            [Number(0.65f, 0f, 5f, "Seconds after it sticks before you can set it off.")] internal static Fix Arms;
            [Number(0.95f, 0.1f, 5f, "Size of the blast. 1 is a normal grenade.")] internal static Fix ExplosionSize;
        }

        internal static class Sniper
        {
            [Number(7f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(0.9f, 0.05f, 10f, "Seconds you have to aim.")] internal static Fix WindUp;
            [Number(150f, 5f, 300f, "How far it shoots.")] internal static Fix Range;
            [Number(22f, 0f, 200f, "How hard it kicks you back.")] internal static Fix Recoil;
        }

        internal static class Airstrike
        {
            [Number(8f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(34f, 5f, 200f, "How fast you throw the flare.")] internal static Fix ThrowSpeed;
            [Number(0.7f, 0.1f, 10f, "Seconds until the first bomb falls.")] internal static Fix Delay;
            [Number(3.6f, 0.5f, 30f, "From one bomb to the next.")] internal static Fix Gap;
            [Number(0.13f, 0.01f, 3f, "Seconds between two bombs.")] internal static Fix Between;
            [Number(66f, 5f, 200f, "How fast the bombs fall.")] internal static Fix Speed;
            [Number(0.9f, 0.1f, 5f, "Size of each blast. 1 is a normal grenade.")] internal static Fix ExplosionSize;
            internal const int Bombs = 6;
        }

        internal static class Shotgun
        {
            [Number(5f, 0f, 60f, "Seconds to reload both barrels.")] internal static Fix Cooldown;
            [Number(4.7f, 0.5f, 50f, "How close it kills.")] internal static Fix Deadly;
            [Number(12f, 1f, 80f, "How far it still pushes.")] internal static Fix Range;
            [Number(44f, 0f, 200f, "How hard it pushes from close by.")] internal static Fix Push;
            [Number(27f, 0f, 200f, "How hard it kicks you back.")] internal static Fix Recoil;
        }

        internal static class Flamethrower
        {
            [Number(6f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(1.5f, 0.1f, 20f, "Seconds of fuel.")] internal static Fix Fuel;
            [Number(7f, 1f, 40f, "How far the fire reaches.")] internal static Fix Range;
            [Number(3.2f, 0f, 30f, "How fast you can turn it, in radians a second.")] internal static Fix Turn;
            [Number(1.7f, 0f, 20f, "Seconds the ground keeps burning.")] internal static Fix Embers;
        }

        internal static class Mortar
        {
            [Number(5f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(5f, 0f, 60f, "The closest it can land.")] internal static Fix Near;
            [Number(34f, 1f, 150f, "The furthest it can land.")] internal static Fix Far;
            [Number(1.1f, 0.05f, 10f, "Seconds you have to hold for that.")] internal static Fix HoldTime;
            [Number(0.65f, 0.05f, 10f, "Seconds the shell is gone.")] internal static Fix Flight;
            [Number(72f, 5f, 200f, "How fast it comes down.")] internal static Fix Speed;
            [Number(1.6f, 0.1f, 5f, "Size of the blast. 1 is a normal grenade.")] internal static Fix ExplosionSize;
        }

        internal static class Tripwire
        {
            [Number(6f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(20f, 2f, 100f, "The longest wire.")] internal static Fix Range;
            [Number(0.7f, 0f, 10f, "Seconds before it works.")] internal static Fix Arms;
            [Number(12f, 0.5f, 120f, "Seconds it stays.")] internal static Fix Lasts;
            [Number(0.6f, 0.1f, 5f, "Size of the blast. 1 is a normal grenade.")] internal static Fix ExplosionSize;
        }

        internal static class SupplyDrop
        {
            [Number(9f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(13f, 0f, 100f, "How far away you can call it.")] internal static Fix Range;
            [Number(16f, 1f, 100f, "How fast it comes down.")] internal static Fix Speed;
            [Number(9f, 0.5f, 60f, "Seconds it waits on the ground.")] internal static Fix Lasts;
        }

        internal static class Flashbang
        {
            [Number(4.5f, 0f, 60f, Wait)] internal static Fix Cooldown;
            [Number(36f, 5f, 200f, "How fast you throw it.")] internal static Fix Speed;
            [Number(0.6f, 0.05f, 10f, "Seconds until it goes off.")] internal static Fix Fuse;
            [Number(16f, 1f, 100f, "How far it blinds.")] internal static Fix Range;
            [Number(1.5f, 0.05f, 10f, "Seconds somebody right next to it sees nothing.")] internal static Fix Daze;
        }

        private static void LoadGear(ConfigFile file)
        {
            foreach (Type group in typeof(Tuning).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Static))
            foreach (FieldInfo field in group.GetFields(BindingFlags.NonPublic | BindingFlags.Static))
                if (field.GetCustomAttribute<NumberAttribute>() is { } number)
                    field.SetValue(null, Number(file, Regex.Replace(group.Name, "(?<=[a-z])(?=[A-Z])", " "), field.Name, number.Usual, number.Min, number.Max, number.About));
        }
    }
}
