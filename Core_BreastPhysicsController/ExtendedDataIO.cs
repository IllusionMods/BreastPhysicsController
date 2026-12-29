using ExtensibleSaveFormat;
using KKAPI.Maker;
using MessagePack;
using System;
using System.IO;

namespace BreastPhysicsController
{
    internal static class ExtendedDataIO
    {
        private static readonly string ExtendedDataID_ver1 = "BreastDynamicBoneController";
        private static readonly string ExtendedDataKey_ver1 = "BrestDynamicBoneParameter";

        public static bool LoadExtendedData(ParamCharaController controller)
        {
#if DEBUG
            BreastPhysicsController.Logger.LogDebug("Call LoadExtendedData");
#endif

            if (LoadExtendedData_ver2(controller)) return true;
            if (LoadExtendedData_ver1(controller)) return true;

            return false;
        }

        private static bool LoadExtendedData_ver1(ParamCharaController controller)
        {
#if DEBUG
            BreastPhysicsController.Logger.LogDebug("Call LoadExtendedData_ver1");
#endif
            var chaFile = MakerAPI.LastLoadedChaFile ?? controller.ChaFileControl;
            var dataVer1 = ExtendedSave.GetExtendedDataById(chaFile, ExtendedDataID_ver1);

            if (dataVer1 != null)
            {
#if DEBUG
                BreastPhysicsController.Logger.LogDebug("Found ver1 ExtendedData.");
#endif
                Compatibility.BreastDynamicBoneParameter paramVer1 = new Compatibility.BreastDynamicBoneParameter();
                if (dataVer1.data.TryGetValue(ExtendedDataKey_ver1, out var byteDBParams) && byteDBParams is byte[] bytes)
                {
                    if (paramVer1.SetParamByte(bytes))
                    {
                        BreastPhysicsController.Logger.LogInfo("Loaded ver1 parameters from ExtendedData.");
                        if (paramVer1.CopyParamsTo(controller.paramCustom))
                        {
                            foreach (ParamBustCustom bust in controller.paramCustom.GetAllBustParameters())
                            {
                                bust.enabled = true;
                            }
                            controller.Enabled = true;

                            return true;
                        }
                        else
                        {
#if DEBUG
                            BreastPhysicsController.Logger.LogDebug("Failed copy ver1 parameters to controller");
#endif
                        }
                    }
                    else
                    {
                        BreastPhysicsController.Logger.LogError("Loaded ver1 parameters from ExtendedData is invalid.");
                    }
                }
            }
#if DEBUG
            BreastPhysicsController.Logger.LogDebug("Not found ver1 plugin data.");
#endif
            return false;
        }

        private static bool LoadExtendedData_ver2(ParamCharaController controller)
        {
#if DEBUG
            BreastPhysicsController.Logger.LogDebug("Call LoadExtendedData_ver2");
#endif
            var data = controller.GetExtendedData();

            if (data != null)
            {
#if DEBUG
                BreastPhysicsController.Logger.LogDebug("Found BodyPhysicsController plugin data");
#endif
                if (data.data.TryGetValue(ParamCharaController.ExtendedDataKey, out var byteCharaParam) && byteCharaParam is byte[] bytes)
                {
#if DEBUG
                    BreastPhysicsController.Logger.LogDebug("Found ParamChara data");
#endif
                    controller.paramCustom = LZ4MessagePackSerializer.Deserialize<ParamChara>(bytes);
                    controller.Enabled = (bool)data.data["ControllerEnabled"];
                    return true;
                }
                else
                {
#if DEBUG
                    BreastPhysicsController.Logger.LogDebug("Not found ParamChara data");
#endif
                }
            }
#if DEBUG
            BreastPhysicsController.Logger.LogDebug("Not found ver2 plugin data.");
#endif
            return false;
        }

        private static void LogMissingDefaultParamFile(string path)
        {
            BreastPhysicsController.Logger.LogWarning($"Default parameter file not found at '{path}'. Open the controller window and click 'Tools -> Save as default' to create one, or set 'Using default status mode' to DontUse.");
        }

        public static bool LoadExtendedData(out ParamChara paramChara, string path)
        {
            if (!File.Exists(path))
            {
                LogMissingDefaultParamFile(path);
                paramChara = null;
                return false;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                paramChara = LZ4MessagePackSerializer.Deserialize<ParamChara>(bytes);
                return true;
            }
            catch (FileNotFoundException)
            {
                LogMissingDefaultParamFile(path);
                paramChara = null;
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                LogMissingDefaultParamFile(path);
                paramChara = null;
                return false;
            }
            catch (IOException e)
            {
                BreastPhysicsController.Logger.LogWarning($"Failed opening default parameter file '{path}': {e.Message}");
                paramChara = null;
                return false;
            }
            catch (Exception e)
            {
                BreastPhysicsController.Logger.LogWarning($"Failed loading default parameter file '{path}': {e.Message}");
                paramChara = null;
                return false;
            }
        }

        public static void SaveExtendedData(ParamCharaController controller)
        {
            if (controller.paramCustom == null)
            {
                controller.SetExtendedData(null);
                return;
            }
            
            var data = new PluginData();
            data.version = controller.ExtendedDataVersion;
            data.data.Add("ControllerEnabled", controller.Enabled);
            data.data.Add(ParamCharaController.ExtendedDataKey, controller.paramCustom.Serialize());
            controller.SetExtendedData(data);
        }

        public static bool SaveParamChara(ParamCharaController controller, string path)
        {
            byte[] value = controller.paramCustom?.Serialize();
            if (value == null) return false;

            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
                {
                    fs.Write(value, 0, value.Length);
                }
                return true;
            }
            catch (Exception e)
            {
                BreastPhysicsController.Logger.LogError($"Failed saving default parameter file '{path}': {e.Message}");
                return false;
            }
        }
    }
}
