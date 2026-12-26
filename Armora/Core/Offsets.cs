namespace AotForms
{
    internal static class Offsets
    {
        
        internal static uint Il2Cpp;
        internal static uint UnityCpp;
        internal static uint InitBase = 0xA278514;
        internal const uint InitBaseNormal = 0xA150120;
        internal const uint InitBaseMax = 0xA278514;

        internal static readonly uint[] InitBaseCandidates = new uint[]
        {
            0xA278514,
            0xA150120,
            0xA515030,
            0xA3E7334,
            0xA4632F0,
            0xA342EFC,
            0xA5BC344,
        };

        internal static void ApplyPackagePreset(string packageName)
        {
            bool isMax = !string.IsNullOrEmpty(packageName) &&
                         packageName.IndexOf("freefiremax", System.StringComparison.OrdinalIgnoreCase) >= 0;

            InitBase = isMax ? InitBaseMax : InitBaseNormal;
            MainCameraTransform = isMax ? 0x2CCu : 0x2C8u;
            Player_ShadowBase = isMax ? 0x1DC0u : 0x1DB8u;
            ShadowState = Player_ShadowBase;
        }

        internal static bool DetectInitBase()
        {
            if (Il2Cpp == 0) return false;

            foreach (var candidate in InitBaseCandidates)
            {
                if (InternalMemory.Read<uint>(Il2Cpp + candidate, out uint basePtr) && basePtr != 0 &&
                    InternalMemory.Read<uint>(basePtr, out uint gf) && gf != 0 &&
                    InternalMemory.Read<uint>(gf + StaticClass, out uint sgf) && sgf != 0 &&
                    InternalMemory.Read<uint>(sgf, out uint curGame) && curGame != 0)
                {
                    InitBase = candidate;
                    bool isMax = candidate == InitBaseMax || candidate == 0xA515030;
                    MainCameraTransform = isMax ? 0x2CCu : 0x2C8u;
                    Player_ShadowBase = isMax ? 0x1DC0u : 0x1DB8u;
                    ShadowState = Player_ShadowBase;
                    return true;
                }
            }
            return false;
        }

        internal static uint InSnowSlideWayDashing = 0x0;
        internal static uint Nogravityfly = 0x15E8;
        internal static uint StaticClass = 0x5C;
        internal static uint CurrentMatch = 0x50;
        internal static uint CurrentMatchGame = 0x4;
        internal static uint MatchStatus = 0x8C;
        internal static uint LocalPlayer = 0x94;
        internal static uint DictionaryEntities = 0x6C;
        internal static uint GameTimer = 0x10;
        internal static uint FixedDeltaTime = 0x24;

        internal static uint Player_IsDead = 0x50;
        internal static uint Player_Name = 0x35C;
        internal static uint Player_Data = 0x48;
        internal static uint IsClientBot = 0x364;
        internal static uint TeamModeID = 0x294;
        internal static uint Player_ShadowBase = 0x1DC0;
        internal static uint XPose = 0x78;
        internal static uint PlayerID = 0x268;

        internal static uint Player_BaseProfileInfo = 0x1A74;
        internal static uint Player_Profile = 0x1A74;
        internal static uint Player_LevelPtr = 0x1A74;
        internal static uint Profile_AccountID = 0x8;
        internal static uint Profile_Region = 0x0;
        internal static uint Profile_Level = 0x14;
        internal static uint Profile_NickName = 0x0;
        internal static uint Profile_ClanName = 0x0;
        internal static uint Profile_ClanID = 0x0;
        internal static uint Profile_Rank = 0x58;
        internal static uint Profile_RankPoint = 0x5C;
        internal static uint Profile_BRPeakRankPos = 0x0;
        internal static uint Profile_CSRank = 0x0;
        internal static uint Profile_CSRankPoint = 0x0;
        internal static uint Profile_CSPeakRankPos = 0x0;
        internal static uint Profile_GroupMemberCnt = 0x0;
        internal static uint Profile_GroupMode = 0x0;
        internal static uint Profile_WorkshopMap = 0x0;
        internal static uint Profile_MatchMode = 0x0;
        internal static uint Profile_GameMode = 0x0;
        internal static uint Profile_MapID = 0x0;
        internal static uint Profile_HasPveTalent = 0x0;
        internal static uint Profile_RoomID = 0x0;
        internal static uint Profile_RoomType = 0x0;
        internal static uint Profile_RoomMember = 0x0;
        internal static uint Profile_RoomMaxMember = 0x0;
        internal static uint Profile_GroupID = 0x0;
        internal static uint Profile_StreakWins = 0x0;

        internal static uint AvatarManager = 0x544;
        internal static uint Avatar = 0xA8;
        internal static uint Avatar_IsVisible = 0x99;
        internal static uint Avatar_Data = 0x14;
        internal static uint Avatar_Data_IsTeam = 0x59;

        internal static uint MainCameraTransform = 0x2CC;
        internal static uint FollowCamera = 0x4D4;
        internal static uint Camera_IntPtr = 0x8;
        internal static uint Camera = 0x18;
        internal static uint AimRotation = 0x480;
        internal static uint FollowCamera_m_RightOffset = 0x0;
        internal static uint FollowCamera_m_UpOffset = 0x0;
        internal static uint FollowCamera_m_VisionSpeed = 0x0;

        internal static uint LockedAimingCollider = 0x54;
        internal static uint Collider = 0x528;
        internal static uint AimbotVisible = 0x528;

        internal static uint CurrentObserver = 0xB4;
        internal static uint ObserverPlayer = 0x28;
        internal static uint m_LocalObserver = 0xB4;
        internal static uint m_TargetPlayer = 0x28;

        internal static uint UserControl = 0x0;
        internal static uint AxisData = 0x0;
        internal static uint IsTouched = 0x0;
        internal static uint FingerInDashArea = 0x0;
        internal static uint LockFingerInDashArea = 0x0;
        internal static uint DashByMovingJoystick = 0x0;

        internal static uint EnableAccelerationOnFalling = 0x0;
        internal static uint EnableLowFallingSwapWeapon = 0x0;
        internal static uint RotationSensitivityMin = 0x0;
        internal static uint RotationSensitivityMax = 0x0;
        internal static uint AimRotationSensitivityMin = 0x0;
        internal static uint AimRotationSensitivityMax = 0x0;

        internal static uint Weapon = 0x474;
        internal static uint WeaponData = 0x58;
        internal static uint Weapon_ItemId = 0x494;
        internal static uint WeaponSkinMap = 0x0;
        internal static uint WeaponRecoil = 0x0C;
        internal static uint UnkPlayerWeaponInfoClass = 0x4B4;
        internal static uint IsCombineWeapon = 0x0;
        internal static uint WeaponOnHand = 0x54;
        internal static uint CombineWeaponOnHand = 0x58;
        internal static uint Weapon_Info = 0x64;
        internal static uint WeaponID = 0x14;
        internal static uint Weapon_FireDelay = 0x0;
        internal static uint FireDelay = 0x0;
        internal static uint Weapon_IsSighting = 0x5CC;
        internal static uint ViewMatrix = 0xE0;
        internal static uint MatrixFromGameObject = 0x1C;
        internal static uint TransformIndex = 0x20;

        internal static uint Weapon_FireComponent = 0x0;
        internal static uint Weapon_ChangeWeaponTime = 0x0;
        internal static uint Weapon_ChangeWeaponAnimSpeed = 0x0;
        internal static uint Weapon_LastFireTickCount = 0x0;
        internal static uint Weapon_LastFiringTime = 0x0;
        internal static uint Weapon_LastPullBoltTime = 0x0;
        internal static uint Weapon_NotReadyTimeFromPreWeapon = 0x0;
        internal static uint Weapon_LastStartFireReqTickCount = 0x0;
        internal static uint Weapon_LastSwapSuccessTime = 0x0;

        internal static uint WeaponFireComponent_FireInterval = 0x0;

        internal static uint sAim1 = 0x5CC;
        internal static uint isFiring = 0x5CC;
        internal static uint pomba = 0x5CC;

        internal static uint sAim2 = 0xA50;
        internal static uint sAimAux = 0xA54;
        internal static uint AuxAimInfo = 0xA54;
        internal static uint sAimAdjusted = 0xA58;
        internal static uint AimRotationPrev = 0x140C;
        internal static uint CurrentAimRotation = 0x141C;
        internal static uint AimRotationBackup = 0x142C;
        internal static uint ShadowTargetRot = 0x44;
        internal static uint Mirando = 0x214;
        internal static uint weaponinfo = 0xA50;

        internal static uint sAim3 = 0x38;
        internal static uint sAim4 = 0x2C;
        internal static uint lund = 0x38;
        internal static uint dick = 0x2C;
        internal static uint bullet_hit = 0x2C;
        internal static uint guntipposition = 0x38;

        internal static uint SilentFiring = 0x0;
        internal static uint SilentHit = 0x0;

        internal static uint LocalPlayerAttributes = 0x540;
        internal static uint PlayerAttributes = 0x540;
        internal static uint NoReload = 0xC1;
        internal static uint UnlimitedAmmo = 0xE0;
        internal static uint DamageAdditionScale = 0x0;
        internal static uint ExecuteDamageScale = 0x0;
        internal static uint BuffWeaponDamageScale = 0x0;
        internal static uint BuffWeaponAmmoClip = 0x0;
        internal static uint ActiveSkillCDReduction = 0x0;
        internal static uint PetSkillCDReduction = 0x0;
        internal static uint Player_FastSwitch = 0x0;
        internal static uint RapidfirePtr = 0x1C8;
        internal static uint FireInterval = 0x1C8;
        internal static uint FireIntervalScaleTwo = 0x1C8;
        internal static uint FireRate = 0x1C8;
        internal static uint m_FireIntervalScale = 0x1C8;
        internal static uint FallingSpeedUpScale = 0x0;
        internal static uint RunSpeedUpScale = 0x0;
        internal static uint WalkDownSpeedScale = 0x0;

        internal static uint Player_SecondaryWeapon = 0x0;
        internal static uint Player_WeaponFireComponent = 0x0;

        internal static uint LevelObjectManager = 0x0;
        internal static uint LevelObjectManagerAlt = 0x0;
        internal static uint LootTransformComponent = 0x0;
        internal static uint LootPickupList = 0x0;
        internal static uint LootPickupListAlt = 0x0;

        internal static uint isBotOffs = 0x0;
        internal static uint HeadCollider = 0x528;
        internal static uint ReplaceCollider = 0x54;
        internal static uint Silents = 0x38;
        internal static uint Silentr = 0x2C;
        internal static uint Player_IsFemale = 0xB9;

        internal static uint PlayerPhysXData = 0x1414;
        internal static uint PhysXPosition = 0x20;
        internal static uint PhysXVerticalSpeed = 0x2C;
        internal static uint PlayerGroundHitResult = 0x1400;

        // Map Teleport offsets
        internal static uint UIBaseScene = 0x8;
        internal static uint m_BigMapCtrl = 0x25C;
        internal static uint m_MapContentCtrl = 0x60;
        internal static uint m_LocalMapMarkController = 0x9C;
        internal static uint markpos = 0x64;

        internal static uint UIBaseScene64 = 0x10;
        internal static uint m_BigMapCtrl64 = 0x408;
        internal static uint m_MapContentCtrl64 = 0x98;
        internal static uint m_LocalMapMarkController64 = 0xE8;
        internal static uint markpos64 = 0xA0;

        // Aliases for compatibility
        internal static uint Unity = 0x0;
        internal static uint LocalPlayerIsFiring = sAim1;
        internal static uint LastAimingInfoFromWeapon = sAim2;
        internal static uint WeaponInfo = sAim2;
        internal static uint GunTipPosition = sAim3;
        internal static uint BulletHit = sAim4;
        internal static uint BaseProfileInfo = Player_BaseProfileInfo;
        internal static uint StartPosition = GunTipPosition;
        internal static uint RayDir = BulletHit;
        internal static uint WeaponInfoOnWeapon = Weapon_Info;
        internal static uint ShadowState = Player_ShadowBase;
        internal static uint m_PlayerID = PlayerID;
        internal static uint LevelUp = Player_BaseProfileInfo;
        internal static uint GameFacade = 0xA278514;
        internal static uint AimbotVisibleColider = Collider;
    }
}
