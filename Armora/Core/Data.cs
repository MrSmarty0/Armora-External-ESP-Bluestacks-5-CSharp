using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace AotForms
{

    internal static class Data
    {
        internal static bool IsGameRunning => Core.HaveMatrix && Core.LocalPlayer != 0;

        private static bool lastRapidFireState = false;
        private static Dictionary<ulong, float> originalFireIntervalValues = new Dictionary<ulong, float>();
        private static int _consecutiveChainFailures = 0;
        private const int ResetThreshold = 60;

        internal static volatile bool IsRunning;

        internal static void Stop()
        {
            IsRunning = false;
            ResetCache();
            Core.LocalPlayer = 0;
            Core.MatchStatus = 0;
            Offsets.Il2Cpp = 0;
        }

        internal static void Work()
        {
            while (IsRunning)
            {
                System.Threading.Thread.Sleep(5);

                if (!InternalMemory.IsReady || Offsets.Il2Cpp == 0)
                {
                    System.Threading.Thread.Sleep(100);
                    continue;
                }

                if (Offsets.InitBase == 0)
                {
                    Offsets.DetectInitBase();
                }

                var rBaseGameFacade = InternalMemory.Read<uint>(Offsets.Il2Cpp + Offsets.InitBase, out var baseGameFacade);
                if (!rBaseGameFacade || baseGameFacade == 0)
                {
                    if (Offsets.DetectInitBase())
                    {
                        rBaseGameFacade = InternalMemory.Read<uint>(Offsets.Il2Cpp + Offsets.InitBase, out baseGameFacade);
                    }
                    if (!rBaseGameFacade || baseGameFacade == 0)
                    {
                        if (++_consecutiveChainFailures >= ResetThreshold)
                            ResetCache();
                        continue;
                    }
                }

                var rGameFacade = InternalMemory.Read<uint>(baseGameFacade, out var gameFacade);
                if (!rGameFacade || gameFacade == 0)
                {
                    if (++_consecutiveChainFailures >= ResetThreshold)
                        ResetCache();
                    continue;
                }

                var rStaticGameFacade = InternalMemory.Read<uint>(gameFacade + Offsets.StaticClass, out var staticGameFacade);
                if (!rStaticGameFacade || staticGameFacade == 0)
                {
                    if (++_consecutiveChainFailures >= ResetThreshold)
                        ResetCache();
                    continue;
                }

                var rCurrentGame = InternalMemory.Read<uint>(staticGameFacade, out var currentGame);
                if (!rCurrentGame || currentGame == 0)
                {
                    if (++_consecutiveChainFailures >= ResetThreshold)
                        ResetCache();
                    continue;
                }

                var rCurrentMatch = InternalMemory.Read<uint>(currentGame + Offsets.CurrentMatch, out var currentMatch);
                if (!rCurrentMatch || currentMatch == 0)
                {
                    if (++_consecutiveChainFailures >= ResetThreshold)
                        ResetCache();
                    continue;
                }

                if (!InternalMemory.Read<byte>(currentMatch + Offsets.MatchStatus, out var matchStatus) || matchStatus != 1)
                {
                    Core.MatchStatus = 0;
                    ResetCache();
                    continue;
                }

                _consecutiveChainFailures = 0;
                Core.MatchStatus = matchStatus;
                Core.CurrentMatch = currentMatch;

                var rLocalPlayer = InternalMemory.Read<uint>(currentMatch + Offsets.LocalPlayer, out var localPlayer);
                if (!rLocalPlayer || localPlayer == 0)
                {
                    continue;
                }

                Core.LocalPlayer = localPlayer;
                Core.CurrentMatch = currentMatch;
                UpdateObserverMode(localPlayer);

                var rMainTransform = InternalMemory.Read<uint>(localPlayer + Offsets.MainCameraTransform, out var mainTransform);
                if (!rMainTransform || mainTransform == 0)
                {
                    continue;
                }

                var rMainTransformPos = Transform.GetPosition(mainTransform, out var mainPos);
                if (rMainTransformPos)
                {
                    Core.LocalMainCamera = mainPos;
                }

                var rFollowCamera = InternalMemory.Read<uint>(localPlayer + Offsets.FollowCamera, out var followCamera);
                if (!rFollowCamera || followCamera == 0)
                {
                    continue;
                }

                var rCamera = InternalMemory.Read<uint>(followCamera + Offsets.Camera, out var camera);
                if (!rCamera || camera == 0)
                {
                    continue;
                }

                var rCameraBase = InternalMemory.Read<uint>(camera + 0x8, out var cameraBase);
                if (!rCameraBase || cameraBase == 0)
                {
                    continue;
                }

                var rViewMatrix = InternalMemory.Read<Matrix4x4>(cameraBase + Offsets.ViewMatrix, out var viewMatrix);
                if (!rViewMatrix)
                {
                    continue;
                }
                Core.CameraMatrix = viewMatrix;
                Core.HaveMatrix = true;

                var liveEntities = GetEntities(currentGame, Offsets.DictionaryEntities);

                // Remove stale entities so recycled address slots don't carry over IsTeam/IsKnown
                var liveSet = new HashSet<uint>(liveEntities);
                foreach (var staleKey in Core.Entities.Keys.ToList())
                {
                    if (!liveSet.Contains((uint)staleKey))
                        Core.Entities.TryRemove(staleKey, out _);
                }

                foreach (var entity in liveEntities)
                {
                    if (entity == 0) continue;
                    if (entity == localPlayer) continue;

                    Entity player;

                    if (Core.Entities.TryGetValue(entity, out player))
                    {
                        player.Address = entity;

                        if (player.IsTeam == Bool3.True) continue;

                        if (InternalMemory.Read<uint>(entity + Offsets.AvatarManager, out var avatarManager) && avatarManager != 0 &&
                            InternalMemory.Read<uint>(avatarManager + Offsets.Avatar, out var avatar) && avatar != 0)
                        {
                            player.isVisible = InternalMemory.Read<byte>(avatar + Offsets.Avatar_IsVisible, out var visibleRaw) && visibleRaw != 0;

                            if (player.IsTeam == Bool3.Unknown)
                            {
                                if (InternalMemory.Read<uint>(avatar + Offsets.Avatar_Data, out var avatarData) && avatarData != 0 &&
                                    InternalMemory.Read<bool>(avatarData + Offsets.Avatar_Data_IsTeam, out var isTeam))
                                {
                                    if (isTeam)
                                    {
                                        player.IsTeam = Bool3.True;
                                    }
                                    else
                                    {
                                        player.IsTeam = Bool3.False;
                                        player.IsKnown = true;
                                    }
                                }
                            }
                        }

                        if (player.IsTeam == Bool3.Unknown)
                        {
                            if (InternalMemory.Read<int>(entity + Offsets.TeamModeID, out var enemyTeam) &&
                                InternalMemory.Read<int>(localPlayer + Offsets.TeamModeID, out var localTeam) &&
                                localTeam > 0 && enemyTeam > 0)
                            {
                                if (enemyTeam == localTeam)
                                {
                                    player.IsTeam = Bool3.True;
                                }
                                else
                                {
                                    player.IsTeam = Bool3.False;
                                    player.IsKnown = true;
                                }
                            }
                        }

                        if (player.IsTeam == Bool3.True) continue;
                        if (!player.IsKnown) continue;

                        if (Offsets.IsClientBot != 0 &&
                            InternalMemory.Read<byte>(entity + Offsets.IsClientBot, out var botRaw))
                        {
                            player.IsClientBot = botRaw != 0;
                        }

                        bool knocked = false;
                        if (InternalMemory.Read<uint>(entity + Offsets.Player_ShadowBase, out var shadowBase) && shadowBase != 0 &&
                            InternalMemory.Read<int>(shadowBase + Offsets.XPose, out var xpose))
                        {
                            knocked = (xpose == 8 || xpose == 9);
                        }
                        player.IsKnocked = knocked;

                        if (Config.IgnoreKnocked && knocked)
                        {
                            player.IsDead = true;
                            player.Health = 0;
                            player.Distance = 9999f;
                            continue;
                        }

                        var rIsDead = InternalMemory.Read<bool>(entity + Offsets.Player_IsDead, out var isDead);

                        if (rIsDead)
                        {
                            player.IsDead = isDead;
                        }

                        var rNameAddr = InternalMemory.Read<uint>(entity + Offsets.Player_Name, out var nameAddr);
                        if (rNameAddr && nameAddr != 0)
                        {
                            var rNameLen = InternalMemory.Read<int>(nameAddr + 0x8, out var nameLen);
                            if (rNameLen && nameLen > 0)
                            {
                                int charCount = Math.Min(nameLen, 512);
                                var name = InternalMemory.ReadString(nameAddr + 0xC, charCount * 2)?.Trim('\0');
                                if (!string.IsNullOrEmpty(name) && player != null)
                                {
                                    player.Name = name;
                                }
                            }
                        }

                        // Read UID / Profile
                        if (InternalMemory.Read<uint>(entity + Offsets.Player_BaseProfileInfo, out var profileInfo) && profileInfo != 0)
                        {
                            if (InternalMemory.Read<long>(profileInfo + 0x10, out var uidVal) && uidVal > 1000)
                            {
                                player.UID = uidVal;
                                player.ID = uidVal;
                            }
                        }
                        if (player.UID == 0)
                        {
                            if (InternalMemory.Read<long>(entity + 0x2E8, out var uidAlt) && uidAlt > 1000)
                            {
                                player.UID = uidAlt;
                                player.ID = uidAlt;
                            }
                            else
                            {
                                player.UID = (long)(entity & 0xFFFFFFFF);
                                player.ID = player.UID;
                            }
                        }

                        // Level from Profile
                        //if (InternalMemory.Read<uint>(entity + Offsets.Player_Profile, out var profileAddr) && profileAddr != 0)
                        //{
                        //    if (InternalMemory.Read<uint>(profileAddr + Offsets.Profile_Level, out var level))
                        //    {
                        //        player.Level = level;
                        //    }
                        //}

                        if (Config.ESPHealth)
                        {
                            var rDataPool = InternalMemory.Read<uint>(entity + Offsets.Player_Data, out var dataPool);
                            if (rDataPool && dataPool != 0)
                            {
                                var rPoolObj = InternalMemory.Read<uint>(dataPool + 0x8, out var poolObj);
                                if (rPoolObj && poolObj != 0)
                                {
                                    var rPool = InternalMemory.Read<uint>(poolObj + 0x10, out var pool);
                                    if (rPool && pool != 0)
                                    {
                                        var rHealthAddr = InternalMemory.Read<uint>(pool + 0xC, out var healthAddr);
                                        if (rHealthAddr && healthAddr != 0 && healthAddr > 0x10000)
                                        {
                                            if (InternalMemory.Read<short>(healthAddr, out var h))
                                            {
                                                player.Health = h;
                                            }
                                        }
                                        else
                                        {
                                            if (InternalMemory.Read<short>(pool + 0x10, out var h))
                                            {
                                                player.Health = h;
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        // Weapon / GunID
                        bool weaponFound = false;
                        var readWeapon = InternalMemory.Read<uint>(entity + Offsets.Weapon, out var weapon);
                        if (readWeapon && weapon != 0)
                        {
                            var readWeaponData = InternalMemory.Read<uint>(weapon + Offsets.WeaponData, out var weaponData);
                            if (readWeaponData && weaponData != 0)
                            {
                                var readID = InternalMemory.Read<short>(weaponData + Offsets.WeaponID, out var weaponID);
                                if (readID && weaponID != 0)
                                {
                                    player.WeaponName = WeaponNames.Get((int)weaponID);
                                    player.GunID = weaponID;
                                    weaponFound = true;
                                }
                            }
                        }

                        if (!weaponFound)
                        {
                            var rDataPool2 = InternalMemory.Read<uint>(entity + Offsets.Player_Data, out var dataPool2);
                            if (rDataPool2 && dataPool2 != 0)
                            {
                                var rPoolObj2 = InternalMemory.Read<uint>(dataPool2 + 0x8, out var poolObj2);
                                if (rPoolObj2 && poolObj2 != 0)
                                {
                                    var rPool2 = InternalMemory.Read<uint>(poolObj2 + 0x20, out var pool2);
                                    if (rPool2 && pool2 != 0)
                                    {
                                        var rweaponid = InternalMemory.Read<short>(pool2 + 0x10, out var weaponid);
                                        if (rweaponid && weaponid != 0)
                                        {
                                            player.WeaponName = WeaponNames.Get(weaponid);
                                            player.GunID = weaponid;
                                            weaponFound = true;
                                        }
                                    }
                                    if (!weaponFound)
                                    {
                                        var rPoolAlt = InternalMemory.Read<uint>(poolObj2 + 0x10, out var poolAlt);
                                        if (rPoolAlt && poolAlt != 0)
                                        {
                                            var rweaponid = InternalMemory.Read<short>(poolAlt + 0x10, out var weaponid);
                                            if (rweaponid && weaponid != 0)
                                            {
                                                player.WeaponName = WeaponNames.Get(weaponid);
                                                player.GunID = weaponid;
                                                weaponFound = true;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        var rHeadBone = InternalMemory.Read<uint>(entity + (uint)Bones.Head, out var headBone);

                        if (rHeadBone && headBone != 0)
                        {
                            var rHeadTrans = Transform.GetNodePosition(headBone, out var headTransform);

                            if (rHeadTrans)
                            {
                                player.Head = headTransform;
                                player.Distance = Vector3.Distance(mainPos, headTransform);
                            }
                        }

                        var boneOffsets = new[]
                        {
                            Bones.Head, Bones.Neck, Bones.LeftWrist,
                            Bones.Hip, Bones.Root, Bones.RightCalf, Bones.LeftCalf,
                            Bones.RightFoot, Bones.LeftFoot,  Bones.LeftHand,
                            Bones.LeftShoulder, Bones.RightShoulder, Bones.RightWristJoint,
                            Bones.LeftElbow, Bones.RightElbow
                        };
                        foreach (var offset in boneOffsets)
                        {
                            var rBone = InternalMemory.Read<uint>(entity + (uint)offset, out var bone);
                            if (rBone && bone != 0)
                            {
                                var rBonePos = Transform.GetNodePosition(bone, out var boneTransform);
                                if (rBonePos)
                                {
                                    switch (offset)
                                    {
                                        case Bones.Head:
                                            player.Head = boneTransform;
                                            break;
                                        case Bones.Neck:
                                            player.Neck = boneTransform;
                                            player.Spine = boneTransform;
                                            break;
                                        case Bones.LeftWrist:
                                            player.LeftWrist = boneTransform;
                                            player.LeftWristJoint = boneTransform;
                                            break;

                                        case Bones.Hip:
                                            player.Hip = boneTransform;
                                            break;
                                        case Bones.Root:
                                            player.Root = boneTransform;
                                            break;
                                        case Bones.RightCalf:
                                            player.RightCalf = boneTransform;
                                            player.RightAnkle = boneTransform;
                                            break;
                                        case Bones.LeftCalf:
                                            player.LeftCalf = boneTransform;
                                            player.LeftAnkle = boneTransform;
                                            break;
                                        case Bones.RightFoot:
                                            player.RightFoot = boneTransform;
                                            break;
                                        case Bones.LeftFoot:
                                            player.LeftFoot = boneTransform;
                                            break;

                                        case Bones.LeftHand:
                                            player.LeftHand = boneTransform;
                                            break;
                                        case Bones.LeftShoulder:
                                            player.LeftShoulder = boneTransform;
                                            break;
                                        case Bones.RightShoulder:
                                            player.RightShoulder = boneTransform;
                                            break;
                                        case Bones.RightWristJoint:
                                            player.RightWristJoint = boneTransform;
                                            break;
                                        case Bones.RightElbow:
                                            player.RightElbow = boneTransform;
                                            break;
                                        case Bones.LeftElbow:
                                            player.LeftElbow = boneTransform;
                                            break;
                                    }
                                    player.Distance = Vector3.Distance(Core.LocalMainCamera, player.Head);
                                }
                            }
                        }
                    }
                    else
                    {
                        Core.Entities[entity] = new Entity
                        {
                            IsTeam = Bool3.Unknown,
                            IsKnown = false,
                            IsDead = false,
                            Health = 0,
                            IsKnocked = false,
                            Head = Vector3.Zero,
                            LeftWrist = Vector3.Zero,

                            Spine = Vector3.Zero,

                            Root = Vector3.Zero,
                            Hip = Vector3.Zero,
                            RightCalf = Vector3.Zero,
                            LeftCalf = Vector3.Zero,
                            RightFoot = Vector3.Zero,
                            LeftFoot = Vector3.Zero,
                            RightWrist = Vector3.Zero,
                            LeftHand = Vector3.Zero,
                            RightShoulder = Vector3.Zero,
                            RightWristJoint = Vector3.Zero,
                            LeftWristJoint = Vector3.Zero,
                            RightElbow = Vector3.Zero,
                            LeftElbow = Vector3.Zero,
                            Name = ""         // Default name as empty
                        };
                    }
                }
            }
        }

        static List<uint> GetEntities(uint baseGame, uint offset)
        {
            List<uint> entityList = new List<uint>();

            if (!InternalMemory.Read<uint>(baseGame + offset, out uint dict) || dict == 0)
                return entityList;

            if (!InternalMemory.Read<int>(dict + 0x10, out int count) || count < 1 || count > 10000)
                return entityList;

            if (!InternalMemory.Read<uint>(dict + 0xC, out uint entries) || entries == 0)
                return entityList;

            uint start = entries + 0x10;

            for (uint i = 0; i < count; i++)
            {
                uint entry = start + (i * 0x10);

                if (!InternalMemory.Read<int>(entry + 0x0, out int hash) || hash < 0)
                    continue;

                if (!InternalMemory.Read<uint>(entry + 0xC, out uint entity) || entity == 0)
                    continue;

                entityList.Add(entity);
            }

            return entityList;
        }
        private static uint savedLocalPlayer = 0;
        private static bool g_IsInObserveMode = false;
        private static uint g_ObservedPlayer = 0;
        private static void UpdateObserverMode(uint localPlayer)
        {
            g_IsInObserveMode = false;
            g_ObservedPlayer = 0;

            if (localPlayer != 0)
            {
                uint currentObserver = 0;
                if (InternalMemory.Read<uint>((ulong)localPlayer + (ulong)Offsets.CurrentObserver, out currentObserver))
                {
                    g_IsInObserveMode = (currentObserver != 0);

                    if (g_IsInObserveMode)
                    {
                        InternalMemory.Read<uint>((ulong)currentObserver + (ulong)Offsets.ObserverPlayer, out g_ObservedPlayer);
                    }
                }
            }
        }


        internal static void ResetCache()
        {
            Core.HaveMatrix = false;
            Core.Entities = new();
            InternalMemory.Cache = new();
            Core.CurrentMatch = 0;
            _consecutiveChainFailures = 0;
        }
    }
}
