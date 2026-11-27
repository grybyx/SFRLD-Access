using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SkyForceAccess
{
    /// <summary>Tastatur ueber Unitys Input.</summary>
    internal static class Keys
    {
        public static bool Shift
        {
            get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }
        }

        public static bool Ctrl
        {
            get { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); }
        }

        public static bool Alt
        {
            get { return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt); }
        }

        public static bool Down(KeyCode k)
        {
            return Input.GetKeyDown(k);
        }

        /// <summary>Taste ohne Umschalt, Strg und Alt.</summary>
        public static bool Plain(KeyCode k)
        {
            return Input.GetKeyDown(k) && !Shift && !Ctrl && !Alt;
        }

        public static bool WithShift(KeyCode k)
        {
            return Input.GetKeyDown(k) && Shift && !Ctrl;
        }

        public static bool WithCtrl(KeyCode k)
        {
            return Input.GetKeyDown(k) && Ctrl && !Shift;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        /// <summary>Spielfenster hat den Fokus (gesetzt von Plugin.OnApplicationFocus; Unity 5.5 kennt Application.isFocused noch nicht).</summary>
        public static bool Focused = true;

        private static int _ctrlFrame = -1;
        private static bool _ctrlWas;
        private static bool _ctrlEdge;
        private static bool _asyncFailed;

        /// <summary>
        /// Strg allein gedrueckt. Zusaetzlich zu Unitys Eingabe per GetAsyncKeyState abgefragt,
        /// damit es auch mit laufendem Screenreader (JAWS) zuverlaessig ankommt.
        /// </summary>
        public static bool CtrlPressedAlone()
        {
            if (Time.frameCount != _ctrlFrame)
            {
                _ctrlFrame = Time.frameCount;
                bool down = false;
                if (!_asyncFailed)
                {
                    try { down = (GetAsyncKeyState(0x11) & 0x8000) != 0; }
                    catch { _asyncFailed = true; }
                }
                _ctrlEdge = down && !_ctrlWas && Focused;
                _ctrlWas = down;
            }
            bool unity = Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl);
            return (_ctrlEdge || unity) && !Shift && !Alt;
        }
    }

    /// <summary>Xbox-Controller direkt ueber XInput (unabhaengig von der Eingabe des Spiels).</summary>
    internal static class Pad
    {
        public const int Up = 0x0001;
        public const int Down = 0x0002;
        public const int Left = 0x0004;
        public const int Right = 0x0008;
        public const int Start = 0x0010;
        public const int Back = 0x0020;
        public const int LStick = 0x0040;
        public const int RStick = 0x0080;
        public const int LB = 0x0100;
        public const int RB = 0x0200;
        public const int A = 0x1000;
        public const int B = 0x2000;
        public const int X = 0x4000;
        public const int Y = 0x8000;
        // linker Stick als Richtungstasten (nur fuer das Mod-Menue)
        public const int StickUp = 0x10000;
        public const int StickDown = 0x20000;
        public const int StickLeft = 0x40000;
        public const int StickRight = 0x80000;
        // rechter Stick als Richtungstasten (Navigator-Auswahl)
        public const int RStickUp = 0x100000;
        public const int RStickDown = 0x200000;
        public const int RStickLeft = 0x400000;
        public const int RStickRight = 0x800000;
        // Trigger als Tasten
        public const int LT = 0x1000000;
        public const int RT = 0x2000000;

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputGamepad
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputState
        {
            public uint dwPacketNumber;
            public XInputGamepad Gamepad;
        }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState14(uint index, out XInputState state);

        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState910(uint index, out XInputState state);

        [DllImport("xinput1_3.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState13(uint index, out XInputState state);

        private static int _lib; // 0 noch unbekannt, 1..3 Bibliothek, -1 keine
        private static int _index = -1;
        private static float _nextScan;
        private static int _cur;
        private static int _prev;

        public static bool Connected { get { return _index >= 0; } }

        /// <summary>Linker Stick roh, -1 bis 1 (x rechts, y oben).</summary>
        public static float LX;
        public static float LY;
        public static int Buttons { get { return _cur; } }

        public static void Update()
        {
            _prev = _cur;
            _cur = 0;
            LX = 0f;
            LY = 0f;
            if (_lib < 0) return;
            try
            {
                XInputState st;
                if (_index >= 0)
                {
                    if (Read((uint)_index, out st)) _cur = Decode(st, _prev);
                    else _index = -1;
                }
                if (_index < 0 && Time.realtimeSinceStartup >= _nextScan)
                {
                    _nextScan = Time.realtimeSinceStartup + 2f;
                    for (uint i = 0; i < 4; i++)
                    {
                        if (Read(i, out st))
                        {
                            _index = (int)i;
                            _cur = Decode(st, _prev);
                            Log.Write("Controller gefunden an Platz " + (i + 1));
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("XInput nicht verfügbar: " + ex.Message);
                _lib = -1;
            }
        }

        private static bool Read(uint index, out XInputState st)
        {
            st = new XInputState();
            if (_lib == 0)
            {
                _lib = Probe();
                if (_lib < 0) return false;
            }
            uint res;
            if (_lib == 1) res = GetState14(index, out st);
            else if (_lib == 2) res = GetState910(index, out st);
            else res = GetState13(index, out st);
            return res == 0;
        }

        private static int Probe()
        {
            XInputState st;
            try { GetState14(0, out st); Log.Write("XInput 1.4"); return 1; } catch { }
            try { GetState910(0, out st); Log.Write("XInput 9.1.0"); return 2; } catch { }
            try { GetState13(0, out st); Log.Write("XInput 1.3"); return 3; } catch { }
            Log.Write("Kein XInput gefunden, Controller-Funktionen des Mods aus.");
            return -1;
        }

        private static int Decode(XInputState st, int prev)
        {
            int b = st.Gamepad.wButtons;
            int ly = st.Gamepad.sThumbLY;
            int lx = st.Gamepad.sThumbLX;
            LX = lx / 32767f;
            LY = ly / 32767f;
            // Hysterese: einschalten bei 22000, halten bis 12000
            b |= Axis(ly, prev, StickUp, StickDown);
            b |= Axis(lx, prev, StickRight, StickLeft);
            b |= Axis(st.Gamepad.sThumbRY, prev, RStickUp, RStickDown);
            b |= Axis(st.Gamepad.sThumbRX, prev, RStickRight, RStickLeft);
            b |= Trigger(st.Gamepad.bLeftTrigger, prev, LT);
            b |= Trigger(st.Gamepad.bRightTrigger, prev, RT);
            return b;
        }

        private static int Trigger(int value, int prev, int bit)
        {
            if (value > 140 || (value > 60 && (prev & bit) != 0)) return bit;
            return 0;
        }

        private static int Axis(int value, int prev, int posBit, int negBit)
        {
            if (value > 22000 || (value > 12000 && (prev & posBit) != 0)) return posBit;
            if (value < -22000 || (value < -12000 && (prev & negBit) != 0)) return negBit;
            return 0;
        }

        public static bool Pressed(int mask)
        {
            return (_cur & mask) != 0 && (_prev & mask) == 0;
        }

        public static bool Released(int mask)
        {
            return (_cur & mask) == 0 && (_prev & mask) != 0;
        }

        public static bool Held(int mask)
        {
            return (_cur & mask) == mask;
        }

        /// <summary>Gedrueckte Tasten als lesbarer Text, z. B. "A+LT".</summary>
        public static string Names(int b)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int[] bits = { A, B, X, Y, LB, RB, LT, RT, Back, Start, LStick, RStick, Up, Down, Left, Right };
            string[] names = { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "View", "Menu", "L3", "R3", "Hoch", "Runter", "Links", "Rechts" };
            for (int i = 0; i < bits.Length; i++)
            {
                if ((b & bits[i]) == 0) continue;
                if (sb.Length > 0) sb.Append('+');
                sb.Append(names[i]);
            }
            return sb.Length == 0 ? "keine" : sb.ToString();
        }

        public static bool AnyNewPress
        {
            get { return (_cur & ~_prev) != 0; }
        }
    }
}
