using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Emqo.infinitefirepower.Tests
{
    [TestClass]
    public class MagazineAmmoStateResolverTests
    {
        [TestMethod]
        public void Resolve_UsesCurrentMagazineCapacity_WhenCurrentStateHasMagazine()
        {
            byte[] currentState = CreateState(321);
            byte[] cachedState = CreateState(654);

            MagazineAmmoState resolved = MagazineAmmoStateResolver.Resolve(
                currentState,
                cachedState,
                fallbackMagazineId: 777,
                fallbackAmmoCapacity: 30,
                tryGetMagazineCapacity: magazineId => magazineId == 321 ? (byte?)20 : 100);

            Assert.AreEqual((ushort)321, resolved.MagazineId);
            Assert.AreEqual((byte)20, resolved.AmmoCapacity);
        }

        [TestMethod]
        public void Resolve_UsesCachedMagazineCapacity_WhenCurrentStateHasNoMagazine()
        {
            byte[] currentState = CreateState(0);
            byte[] cachedState = CreateState(654);

            MagazineAmmoState resolved = MagazineAmmoStateResolver.Resolve(
                currentState,
                cachedState,
                fallbackMagazineId: 777,
                fallbackAmmoCapacity: 30,
                tryGetMagazineCapacity: magazineId => magazineId == 654 ? (byte?)100 : 20);

            Assert.AreEqual((ushort)654, resolved.MagazineId);
            Assert.AreEqual((byte)100, resolved.AmmoCapacity);
        }

        [TestMethod]
        public void Resolve_UsesFallbackMagazineCapacity_WhenNoStateProvidesMagazine()
        {
            byte[] currentState = CreateState(0);
            byte[] cachedState = CreateState(0);

            MagazineAmmoState resolved = MagazineAmmoStateResolver.Resolve(
                currentState,
                cachedState,
                fallbackMagazineId: 777,
                fallbackAmmoCapacity: 30,
                tryGetMagazineCapacity: magazineId => magazineId == 777 ? (byte?)50 : null);

            Assert.AreEqual((ushort)777, resolved.MagazineId);
            Assert.AreEqual((byte)50, resolved.AmmoCapacity);
        }

        [TestMethod]
        public void Resolve_FallsBackToGunAmmoCapacity_WhenMagazineCapacityCannotBeResolved()
        {
            byte[] currentState = CreateState(321);
            byte[] cachedState = CreateState(0);

            MagazineAmmoState resolved = MagazineAmmoStateResolver.Resolve(
                currentState,
                cachedState,
                fallbackMagazineId: 777,
                fallbackAmmoCapacity: 30,
                tryGetMagazineCapacity: _ => null);

            Assert.AreEqual((ushort)321, resolved.MagazineId);
            Assert.AreEqual((byte)30, resolved.AmmoCapacity);
        }

        [TestMethod]
        public void Apply_WritesMagazineIdAndAmmoCapacity_ToWeaponState()
        {
            byte[] state = CreateState(0);

            MagazineAmmoStateResolver.Apply(state, new MagazineAmmoState(654, 100));

            Assert.AreEqual((ushort)654, MagazineAmmoStateResolver.ExtractMagazineId(state));
            Assert.AreEqual((byte)100, state[10]);
        }

        private static byte[] CreateState(ushort magazineId)
        {
            byte[] state = new byte[11];
            state[8] = (byte)(magazineId & 0xFF);
            state[9] = (byte)(magazineId >> 8);
            return state;
        }
    }
}
