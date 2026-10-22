package com.abilityarcade;

import android.content.Context;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/** The credential is encrypted by an Android Keystore key and excluded from backup. */
public final class DeviceCredentialStore {
    private static final String ALIAS = "ability_arcade_headset_v1";
    private static final String FILE = "ability_arcade_device_credential";

    private DeviceCredentialStore() { }

    private static File file(Context context) {
        return new File(context.getNoBackupFilesDir(), FILE);
    }

    private static SecretKey key() throws Exception {
        KeyStore store = KeyStore.getInstance("AndroidKeyStore");
        store.load(null);
        if (store.containsAlias(ALIAS)) return (SecretKey) store.getKey(ALIAS, null);
        KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, "AndroidKeyStore");
        generator.init(new KeyGenParameterSpec.Builder(ALIAS,
                KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
                .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
                .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                .build());
        return generator.generateKey();
    }

    public static void save(Context context, String credential) throws Exception {
        if (credential == null || credential.isEmpty()) throw new IllegalArgumentException("Empty credential");
        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
        cipher.init(Cipher.ENCRYPT_MODE, key());
        byte[] iv = cipher.getIV();
        byte[] encrypted = cipher.doFinal(credential.getBytes(StandardCharsets.UTF_8));
        ByteBuffer bytes = ByteBuffer.allocate(1 + iv.length + encrypted.length);
        bytes.put((byte) iv.length).put(iv).put(encrypted);
        File target = file(context);
        File pending = new File(target.getParentFile(), FILE + ".tmp");
        try (FileOutputStream output = new FileOutputStream(pending)) {
            output.write(bytes.array());
            output.getFD().sync();
        }
        if (!pending.renameTo(target)) {
            pending.delete();
            throw new IllegalStateException("Could not persist encrypted credential");
        }
    }

    public static String load(Context context) {
        File source = file(context);
        if (!source.isFile()) return "";
        try (FileInputStream input = new FileInputStream(source)) {
            ByteArrayOutputStream output = new ByteArrayOutputStream();
            byte[] buffer = new byte[512];
            int count;
            while ((count = input.read(buffer)) != -1) {
                output.write(buffer, 0, count);
                if (output.size() > 8192) throw new IllegalStateException("Invalid credential size");
            }
            ByteBuffer bytes = ByteBuffer.wrap(output.toByteArray());
            int ivLength = bytes.get() & 0xff;
            if (ivLength != 12 || bytes.remaining() <= ivLength + 16) throw new IllegalStateException("Invalid credential");
            byte[] iv = new byte[ivLength];
            bytes.get(iv);
            byte[] encrypted = new byte[bytes.remaining()];
            bytes.get(encrypted);
            Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
            cipher.init(Cipher.DECRYPT_MODE, key(), new GCMParameterSpec(128, iv));
            return new String(cipher.doFinal(encrypted), StandardCharsets.UTF_8);
        } catch (Exception ignored) {
            clear(context);
            return "";
        }
    }

    public static void clear(Context context) {
        file(context).delete();
        new File(context.getNoBackupFilesDir(), FILE + ".tmp").delete();
        try {
            KeyStore store = KeyStore.getInstance("AndroidKeyStore");
            store.load(null);
            if (store.containsAlias(ALIAS)) store.deleteEntry(ALIAS);
        } catch (Exception ignored) { }
    }
}
