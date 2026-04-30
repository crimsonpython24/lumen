using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Prototype4.Core
{
    public static class ShadowCasterHelper
    {
        private static readonly BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;

        public static void SetBoxShape(ShadowCaster2D caster, Vector2 size)
        {
            float hw = size.x / 2f;
            float hh = size.y / 2f;
            Vector3[] path = new Vector3[]
            {
                new Vector3(-hw, -hh),
                new Vector3(hw, -hh),
                new Vector3(hw, hh),
                new Vector3(-hw, hh),
            };
            Apply(caster, path);
        }

        public static void Apply(ShadowCaster2D caster, Vector3[] path)
        {
            typeof(ShadowCaster2D)
                .GetField("m_UseRendererSilhouette", Flags)
                ?.SetValue(caster, false);
            typeof(ShadowCaster2D).GetField("m_ShapePath", Flags)?.SetValue(caster, path);
            typeof(ShadowCaster2D)
                .GetField("m_ShapePathHash", Flags)
                ?.SetValue(caster, Random.Range(int.MinValue, int.MaxValue));
        }
    }
}
