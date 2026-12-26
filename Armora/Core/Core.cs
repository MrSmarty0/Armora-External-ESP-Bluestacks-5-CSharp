using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class Core
    {
        internal static IntPtr Handle;
        internal static int Width = -1;
        internal static int Height = -1;
        internal static float X = 0f;
        internal static float Y = 0f;
        internal static bool HaveMatrix = false;
        internal static Matrix4x4 CameraMatrix;
        internal static ulong LocalPlayer;
        internal static Vector3 LocalMainCamera;
        internal static int MatchStatus = 0;
        internal static uint CurrentMatch = 0;
        public static ConcurrentDictionary<long, Entity> Entities = new();

        internal static Vector3 CameraForward
        {
            get
            {
                return new Vector3(
                    CameraMatrix.M13,
                    CameraMatrix.M23,
                    CameraMatrix.M33
                );
            }
        }

        internal static Vector3 CameraRight
        {
            get
            {
                return new Vector3(
                    CameraMatrix.M11,
                    CameraMatrix.M21,
                    CameraMatrix.M31
                );
            }
        }
    }
}
