package com.abilityarcade.tts;

import android.content.Context;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;

/** Reads the Android-only eSpeak NG data archive packaged in this AAR. */
public final class EspeakData {
    private EspeakData() {}

    public static byte[] readAsset(Context context) throws IOException {
        try (InputStream input = context.getAssets().open("ability-espeak-data.zip");
             ByteArrayOutputStream output = new ByteArrayOutputStream()) {
            byte[] buffer = new byte[16384];
            int count;
            while ((count = input.read(buffer)) != -1) {
                output.write(buffer, 0, count);
            }
            return output.toByteArray();
        }
    }
}
