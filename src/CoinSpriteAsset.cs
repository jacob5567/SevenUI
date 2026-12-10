using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace SevenUI
{
    // A TextMeshPro sprite asset whose "LunarCoin" is SevenUI's flat coin (FlatSprite.LunarCoin, as in the money row),
    // for text the game writes the coin into as <sprite name="LunarCoin" tint=1>: the costs over paid objects. It holds
    // the one coin, sized against the text's font as the money row's coin is against its amount (CurrencyRow: two
    // thirds of the font size, centered on the capitals, a third of the font size before the digits), with the game's
    // asset as its fallback for every other sprite. Tinted, the white coin takes the text's color, as the game's does.
    internal static class CoinSpriteAsset
    {
        public const string LunarCoinName = "LunarCoin";
        private const string AssetName = "SevenUICoins";
        // TMP scales a sprite by the font size over its asset's point size, so at 100 the coin's metrics are in
        // hundredths of the font size.
        private const int PointSize = 100;

        private static TMP_SpriteAsset source;
        private static TMP_FontAsset sourceFont;
        private static TMP_SpriteAsset coins;

        // The asset to give text in the given font that took its sprites from the given asset (null: TMP's default),
        // or null when the game's coin isn't found there, so the text keeps its own.
        public static TMP_SpriteAsset For(TMP_SpriteAsset textSprites, TMP_FontAsset font)
        {
            TMP_SpriteAsset start = textSprites ? textSprites : TMP_Settings.defaultSpriteAsset;
            if (!start || !font || font.faceInfo.pointSize <= 0) return null;
            if (coins && source == start && sourceFont == font) return coins;
            int hash = TMP_TextUtilities.GetSimpleHashCode(LunarCoinName);
            TMP_SpriteAsset holder = TMP_SpriteAsset.SearchForSpriteByHashCode(start, hash, true, out int index);
            if (!holder || index < 0 || index >= holder.spriteCharacterTable.Count) return null;
            TMP_SpriteCharacter gameCoin = holder.spriteCharacterTable[index];
            coins = Build(holder, start, gameCoin, font.faceInfo);
            source = start;
            sourceFont = font;
            return coins;
        }

        private static TMP_SpriteAsset Build(TMP_SpriteAsset holder, TMP_SpriteAsset fallback, TMP_SpriteCharacter gameCoin,
            FaceInfo font)
        {
            Sprite sprite = FlatSprite.LunarCoin;
            Texture2D texture = sprite.texture;
            TMP_SpriteAsset asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            asset.name = AssetName;
            asset.hideFlags = HideFlags.HideAndDontSave;
            // A version, so TMP doesn't try to upgrade it from the old sprite list. The face info sizes the sprites:
            // hundredths of the font size, with the font's own ascent and descent so the line keeps its height.
            float toHundredths = PointSize / (float)font.pointSize;
            FaceInfo face = holder.faceInfo;
            face.pointSize = PointSize;
            face.scale = 1f;
            face.ascentLine = font.ascentLine * toHundredths;
            face.descentLine = font.descentLine * toHundredths;
            asset.version = holder.version;
            asset.faceInfo = face;
            asset.hashCode = TMP_TextUtilities.GetSimpleHashCode(AssetName);
            asset.spriteSheet = texture;
            asset.material = new Material(holder.material) { name = AssetName };
            asset.material.SetTexture(ShaderUtilities.ID_MainTex, texture);
            asset.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(asset.material.name);
            asset.fallbackSpriteAssets = new System.Collections.Generic.List<TMP_SpriteAsset> { fallback };

            // As the money row's coin: square, its middle on the capitals' middle, the gap after it in its advance.
            float side = CurrencyRow.CoinShareOfFont * PointSize;
            float middle = font.capLine * toHundredths / 2f;
            GlyphMetrics metrics = new GlyphMetrics(side, side, 0f, middle + side / 2f,
                side + CurrencyRow.CoinGapShareOfFont * PointSize);
            TMP_SpriteGlyph glyph = new TMP_SpriteGlyph(0, metrics, new GlyphRect(0, 0, texture.width, texture.height),
                1f, 0, sprite);
            TMP_SpriteCharacter coin = new TMP_SpriteCharacter(gameCoin.unicode, asset, glyph)
            {
                name = LunarCoinName,
                scale = 1f
            };
            // The name's hash as the game's coin has it: the setter hashes it case-sensitively, but a <sprite name=...>
            // tag is looked up by the hash the game's asset was saved with.
            coin.m_HashCode = gameCoin.hashCode;
            asset.spriteGlyphTable.Add(glyph);
            asset.spriteCharacterTable.Add(coin);
            asset.UpdateLookupTables();
            return asset;
        }
    }
}
