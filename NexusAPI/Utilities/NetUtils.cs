using NetMQ;
using NexusAPI.Networking;
using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace NexusAPI.Utilities
{
    public class NetUtils
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        private static NexusProtoSerializer _serializer;



        //This MUST be set
        public static void setProtoClass(NexusProtoSerializer customSerializer) 
        {
            _serializer = customSerializer;
          
        }

        public static byte[] Serialize<T>(T instance)
        {
            return _serializer.Serialize(instance);
        }

        public static T Deserialize<T>(byte[] data)
        {
            return _serializer.Deserialize<T>(data);
        }

        public static NetMQMessage getMultipartMsg(NexusAPI.Networking.Msg msg, byte toServer)
        {
            return getMultipartMsg(msg, toServer, null);
        }

        /// <summary>
        /// Create a multipart message with optional encryption
        /// </summary>
        /// <param name="msg">Message to send</param>
        /// <param name="toServer">Target server ID</param>
        /// <param name="encryptionKey">Optional encryption key (GUID format). If provided, message data will be encrypted.</param>
        /// <returns>NetMQMessage ready to send</returns>
        public static NetMQMessage getMultipartMsg(NexusAPI.Networking.Msg msg, byte toServer, string encryptionKey)
        {
            NetMQMessage message = new NetMQMessage();

            //Create custom byte[] topic. ToServer
            byte[] topicArry = new byte[3];
            topicArry[0] = toServer;

            byte[] channel = BitConverter.GetBytes(msg.PublishChannel);
            topicArry[1] = channel[0];
            topicArry[2] = channel[1];

            message.Append(topicArry);

            /*
             *  0-byte
             * 
             */

            //Get from server
            byte[] fromServer = new byte[1];
            fromServer[0] = NetPublisher.thisID;
            message.Append(fromServer);

            // Serialize the message
            byte[] data = NetUtils.Serialize(msg);

            // Encrypt if key is provided
            if (!string.IsNullOrWhiteSpace(encryptionKey))
            {
                try
                {
                    if (Guid.TryParse(encryptionKey, out Guid keyGuid))
                    {
                        data = Encrypt(data, keyGuid);
                    }
                    else
                    {
                        Log.Warn($"Invalid encryption key format: {encryptionKey}. Message will not be encrypted.");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to encrypt network message");
                }
            }

            message.Append(data);


            return message;
        }


        public static byte[] Encrypt(byte[] data, Guid key)
        {
            using (Aes aesAlg = Aes.Create())
            {
                // Use the first 16 bytes of the GUID as the encryption key
                aesAlg.Key = key.ToByteArray().Take(16).ToArray();
                aesAlg.Mode = CipherMode.CBC;

                // Generate a random IV (Initialization Vector)
                aesAlg.GenerateIV();
                byte[] iv = aesAlg.IV;

                using (MemoryStream msEncrypt = new MemoryStream())
                {
                    // Write the IV to the beginning of the stream
                    msEncrypt.Write(iv, 0, iv.Length);
                    using (ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV))
                    {
                        using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                        {
                            csEncrypt.Write(data, 0, data.Length);
                            csEncrypt.FlushFinalBlock();
                        }
                    }
                    return msEncrypt.ToArray();
                }
            }
        }

        public static byte[] Decrypt(byte[] encryptedData, Guid key)
        {
            using(Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = key.ToByteArray().Take(16).ToArray();
                aesAlg.Mode = CipherMode.CBC;

                // Read the IV from the beginning of the encrypted data
                byte[] iv = new byte[16];
                Array.Copy(encryptedData, 0, iv, 0, 16);
                aesAlg.IV = iv;

                using (MemoryStream msDecrypt = new MemoryStream())
                {
                    using (ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV))
                    {
                        using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Write))
                        {
                            csDecrypt.Write(encryptedData, 16, encryptedData.Length - 16);
                            csDecrypt.FlushFinalBlock();
                        }
                    }
                    return msDecrypt.ToArray();
                }
            }
        }

        
    }





    public interface NexusProtoSerializer
    {

        byte[] Serialize<T>(T instance);

        T Deserialize<T>(byte[] data);

    }
}
