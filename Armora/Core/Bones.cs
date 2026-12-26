namespace AotForms
{
    internal enum Bones : uint
    {
        Head = 0x4DC,
        Root = 0x4F0,
        RootBone = 0x4F4,
        Hip = 0x4E0,
        Spine = 0x4E4,
        Neck = 0x4E4,
        Groin = 0x4EC,

        LeftAnkle = 0x4F8,
        RightAnkle = 0x4FC,
        LeftCalf = 0x4F8,
        RightCalf = 0x4FC,

        LeftFoot = 0x500,
        RightFoot = 0x504,
        LeftHand = 0x508,
        RightHand = 0x4D8,

        LeftShoulder = 0x510,
        RightShoulder = 0x514,
        LeftSholder = 0x510,
        RightSholder = 0x514,

        LeftElbow = 0x524,
        RightElbow = 0x520,

        LeftWrist = 0x51C,
        RightWrist = 0x518,
        LeftWristJoint = 0x51C,
        RightWristJoint = 0x518,

        // Aliases
        LeftToe = LeftFoot,
        RightToe = RightFoot,
        LeftKnee = LeftAnkle,
        RightKnee = RightAnkle,
    }
}
