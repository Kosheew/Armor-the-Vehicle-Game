namespace ArmorRush.Gameplay
{
    /// <summary>A thing on the road, not a zombie, that stops a bullet and reacts to it: a barrel, a thrown rock.</summary>
    public interface IBulletTarget
    {
        void Hit(int damage);
    }
}
