using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-299 (F21.4): a tap on a tall picture opens that picture's building; a newcomer's cart has its own tap.</summary>
    public class MapTapTests
    {
        // AC-c: a shop 1.2 world units tall on its acre; the acre behind it (1.0 up the screen) and a tree behind. A tap high on the roof
        // opens the shop, not the acre behind; a tap on the clear corner of its picture does not.
        [Test]
        public void TallPictureOpensBuilding()
        {
            const int shop = 7, acreBehind = 8, tree = 9;
            var boxes = new List<PictureBox>
            {
                MapTaps.Box(0f, 0f, 1.0f, 1.2f, order: 50, tile: shop),
                MapTaps.Box(0f, 0.9f, 0.4f, 0.7f, order: 40, tile: tree), // a tree standing behind it, drawn first
            };
            Assert.That(MapTaps.Pick(boxes, 0f, 0.3f, out _), Is.EqualTo(shop), "on its wall");
            Assert.That(MapTaps.Pick(boxes, 0f, 1.1f, out _), Is.EqualTo(shop), "high on its roof, where the acre and the tree behind lie");
            Assert.That(MapTaps.Pick(boxes, 0.46f, 0.3f, out _), Is.EqualTo(-1), "the clear corner of its picture is not it");
            Assert.That(MapTaps.Pick(boxes, 0.3f, 1.3f, out _), Is.EqualTo(-1), "above its roof, beside the tree");
            Assert.That(MapTaps.Pick(boxes, 0f, 1.5f, out int order), Is.EqualTo(tree), "the tree above its roof is the tree");
            Assert.That(order, Is.EqualTo(40));
            Assert.That(acreBehind, Is.Not.EqualTo(shop));

            // a tree in front (drawn later) of the building wins where both lie
            boxes[1] = MapTaps.Box(0f, 0.5f, 0.4f, 0.7f, order: 60, tile: tree);
            Assert.That(MapTaps.Pick(boxes, 0f, 0.8f, out _), Is.EqualTo(tree), "a tree in front");
        }

        // AC-c: the cart's tap opens the square's sheet, which lists it; nothing with no cart.
        [Test]
        public void NewcomerCart()
        {
            Simulation sim = Situations.Shops();
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.SquareTile, Is.GreaterThanOrEqualTo(0));
            Assert.That(map.NewcomerCart, Is.Null);
            Assert.That(MapTaps.CartOpens(map), Is.EqualTo(-1), "no cart: nothing to tap");
            sim.State.Shops.Newcomers.Add(new Sim.Core.Business.Rival { Def = -1, Id = "newcomer_chai", Kind = Sim.Core.Definitions.ShopKind.Chai, Pitch = -1, PriceFactor = Sim.Core.Maths.Fixed.One, Stars = Sim.Core.Maths.Fixed.One });
            map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.NewcomerCart, Is.Not.Null, "a newcomer on the cart");
            Assert.That(MapTaps.CartOpens(map), Is.EqualTo(map.SquareTile), "the cart opens the square");
        }
    }
}
