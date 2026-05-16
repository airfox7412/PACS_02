using Api.Entities;
using Api.Library;
using Api.Repositories;
using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Threading.Tasks;
using FellowOakDicom;
using FellowOakDicom.Imaging;
using FellowOakDicom.Imaging.Render;
using Mapster;
using NLog;
using Quartz;

namespace Api.Jobs;

/// <summary>
/// 取得DICOM轉換清單及JPG資料
/// </summary>
public class CheckDicomsJob : IJob
{
    private static Logger logger => LogManager.GetCurrentClassLogger();

    /// <summary>
    /// 檢查DICOM檔轉換清單及圖檔
    /// </summary>
    /// <param name="context"></param>
    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            var pdRep = new PatientDetailRepository();
            var pmRep = new PatientMainRepository();
            var edRep = new ExamDataRepository();
            var dpRep = new DicomPictureRepository();

            // ReSharper disable once StringLiteralTypo
            var ufPath = Path.Combine(SystemConfig.UploadFiles, "dicoms");
            var bakPath = Path.Combine(SystemConfig.PacsFiles, "BackUp");

            //var rootPath = new DirectoryInfo(ufPath);
            var files = Directory.GetFiles(ufPath, "*", SearchOption.AllDirectories);

            foreach (var file in files) //遍歷文件夾下的每個文件
            {
                if (file.Contains(".dcm"))
                {
                    //獲取dicom圖像對象
                    var filename = Path.Combine(ufPath, file);
                    var dicomFile = DicomFile.Open(filename);
                    var studyId = dicomFile.Dataset.GetString(DicomTag.StudyID);
                    var patientName = dicomFile.Dataset.GetString(DicomTag.PatientName);
                    var patientBirthDate = "";
                    var pbDate = dicomFile.Dataset.GetString(DicomTag.PatientBirthDate);
                    if (!string.IsNullOrEmpty(pbDate))
                        patientBirthDate = $"{pbDate.Substring(0, 4)}/{pbDate.Substring(4, 2)}/{pbDate.Substring(6, 2)}";
                    var patientSex = dicomFile.Dataset.GetString(DicomTag.PatientSex);
                    var patientId = dicomFile.Dataset.GetString(DicomTag.PatientID);
                    var sDate = dicomFile.Dataset.GetString(DicomTag.StudyDate);
                    var studyDate = $"{sDate.Substring(0, 4)}/{sDate.Substring(4, 2)}/{sDate.Substring(6, 2)}";
                    var sTime = dicomFile.Dataset.GetString(DicomTag.StudyTime);
                    var studyTime = $"{sTime.Substring(0, 2)}:{sTime.Substring(2, 2)}:{sTime.Substring(4, 2)}";
                    var seriesNumber = dicomFile.Dataset.GetString(DicomTag.SeriesNumber);
                    var modality = dicomFile.Dataset.GetString(DicomTag.Modality);
                    var instanceNumber = dicomFile.Dataset.GetString(DicomTag.InstanceNumber);
                    var bodyPartExamined = "";
                    try
                    {
                        bodyPartExamined = dicomFile.Dataset.GetString(DicomTag.BodyPartExamined);
                    }
                    catch (Exception)
                    {
                        logger.Error("缺少 => BodyPartExamined");
                    }
                    var otherPatientId = "";
                    try
                    {
                        otherPatientId = dicomFile.Dataset.GetString(DicomTag.OtherPatientNames);
                    }
                    catch (Exception)
                    {
                        logger.Error("缺少 => OtherPatientNames");
                    }

                    var institutionName = "";
                    try
                    {
                        institutionName = dicomFile.Dataset.GetString(DicomTag.InstitutionName);
                    }
                    catch (Exception)
                    {
                        institutionName = "秀傳醫院";
                    }

                    var additionalPatientHistory = "";
                    try
                    {
                        additionalPatientHistory = dicomFile.Dataset.GetString(DicomTag.AdditionalPatientHistory);
                    }
                    catch (Exception)
                    {
                        logger.Error("缺少 => AdditionalPatientHistory");
                    }
                    var accessionNumber = dicomFile.Dataset.GetString(DicomTag.AccessionNumber);

                    #region PatientMain
                    var pm = pmRep.DataSet.FirstOrDefault(c => c.PatientId == patientId);
                    var pmmodel = new PatientMain
                    {
                        PatientId = patientId,
                        PatientName = patientName,
                        PatientBirthDate = DateTime.Parse(patientBirthDate),
                        PatientSex = patientSex,
                        OtherPatientId = otherPatientId
                    };
                    if (pm == null)
                        await pmRep.InsertAsync(pmmodel);
                    #endregion

                    #region PatientDetail
                    var model = new PatientDetail
                    {
                        InstitutionName = institutionName,
                        PatientId = patientId,
                        StudyDate = DateTime.Parse(studyDate),
                        StudyTime = DateTime.Parse(studyTime).TimeOfDay,
                        Modality = modality,
                        BodyPartExamined = bodyPartExamined,
                        AdditionalPatientHistory = additionalPatientHistory,
                        AccessionNumber = accessionNumber,
                        SeriesNumber = int.Parse(seriesNumber),
                        InstanceNumber = int.Parse(instanceNumber),
                        StudyId = studyId
                    };
                    try
                    {
                        var pd = pdRep.DataSet.FirstOrDefault(c => c.AccessionNumber == model.AccessionNumber);
                        if (pd == null)
                            await pdRep.InsertAsync(model);
                        else
                        {
                            var id = pd.DetailNo;
                            model.Adapt(pd);
                            pd.DetailNo = id;
                            await pdRep.UpdateAsync(pd);
                        }
                    }
                    catch(Exception ex)
                    {
                        logger.Error(ex.Message);
                    }
                    #endregion

                    #region ExamData
                    var edmodel = new ExamData
                    {
                        StudyId = model.AccessionNumber
                    };
                    var ed = edRep.DataSet.FirstOrDefault(c => c.StudyId == model.AccessionNumber);
                    if (ed == null)
                    {
                        await edRep.InsertAsync(edmodel);
                    }
                    else
                    {
                        var id=ed.ExamDataNo;
                        edmodel.Adapt(ed);
                        ed.ExamDataNo = id;
                        await edRep.UpdateAsync(ed);
                    }
                    #endregion

                    #region 轉換成JPG圖像
                    var jpgPath = Path.Combine(SystemConfig.PacsFiles, patientId);
                    if (!Directory.Exists(jpgPath))
                        Directory.CreateDirectory(jpgPath);

                    var accNo = model.AccessionNumber;
                    if (model.InstanceNumber != null)
                        accNo += $"_{model.InstanceNumber}";
                    var jpgPathName = Path.Combine(jpgPath, $"{accNo}.jpg");
                    try
                    {
                        var dpData = DicomPixelData.Create(dicomFile.Dataset);
                        var image = "";
                        var uid = dicomFile.Dataset.InternalTransferSyntax.UID.UID;
                        logger.Info($"uid => {uid}");
                        image = uid switch
                        {
                            "1.2.840.10008.1.2.4.50" => ConvertDicomToImage24(filename, jpgPathName),
                            "1.2.840.10008.1.2.1" => ConvertDicomToImage161(dicomFile, jpgPathName),
                            "1.2.840.10008.1.2" => ConvertDicomToImage16(dicomFile, jpgPathName),
                            _ => ConvertDicomToImage8(dicomFile, jpgPathName)
                        };

                        dicomFile = null; // 手動釋放資源
                        GC.Collect(); // 強制垃圾回收
                        if (!string.IsNullOrEmpty(image))
                        {
                            var bPath = Path.Combine(bakPath, sDate);
                            if (!Directory.Exists(bPath))
                                Directory.CreateDirectory(bPath);
                            var bakName = "";
                            bakName = Path.Combine(bPath,
                                model.InstanceNumber != null
                                    ? $"{patientId}_{model.AccessionNumber}{model.InstanceNumber}.dcm"
                                    : $"{patientId}_{model.AccessionNumber}.dcm");
                            System.IO.File.Copy(filename, bakName, true);
                            System.IO.File.Delete(filename);
                        }

                        #endregion

                        #region DicomPicture

                        if (image != null)
                        {
                            var dpmodel = new DicomPicture
                            {
                                StudyId = model.AccessionNumber,
                                Image = image
                            };
                            var dp = dpRep.DataSet.FirstOrDefault(c => c.StudyId == model.AccessionNumber &&
                                                                       c.Image == image);
                            if (dp == null)
                                await dpRep.InsertAsync(dpmodel);
                            else
                            {
                                var id = dp.Id;
                                dpmodel.Adapt(dp);
                                dp.Id = id;
                                await dpRep.UpdateAsync(dp);
                            }
                        }

                        #endregion

                        System.Diagnostics.Debug.WriteLine(file);
                        logger.Info(file);
                    }
                    catch (Exception ex)
                    {
                        logger.Error(ex.Message);
                    }
                }
            }
            logger.Info("檢查結束");
        }
        catch (Exception ex)
        {
            logger.Error($"檢查資料錯誤: {ex}");
        }
    }
    private static string ConvertDicomToImage8(DicomFile dicomFile, string outputFilePath)
    {
        try
        {
            var dpData = DicomPixelData.Create(dicomFile.Dataset);
            var pixelData = PixelDataFactory.Create(dpData, 0);
            var width = pixelData.Width;
            var height = pixelData.Height;
            if (pixelData is GrayscalePixelDataU8 grayData8)
            {
                var pixels = grayData8.Data;
                ushort maxVal = pixels.Max();
                ushort minVal = pixels.Min();
                double compressFactor = 255.0 / (maxVal - minVal);

                Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
                BitmapData bmpData = bitmap.LockBits(new System.Drawing.Rectangle(0, 0, width, height),
                                                     ImageLockMode.WriteOnly,
                                                     bitmap.PixelFormat);
                unsafe
                {
                    var ptr = (byte*)bmpData.Scan0;
                    for (var i = 0; i < height; i++)
                    {
                        for (var j = 0; j < width; j++)
                        {
                            var grayGdi = (int)((pixels[i * width + j] - minVal) * compressFactor);
                            grayGdi = Math.Clamp(grayGdi, 0, 255); // 確保範圍
                            ptr[(i * bmpData.Stride) + (j * 3)] = (byte)grayGdi;
                            ptr[(i * bmpData.Stride) + (j * 3) + 1] = (byte)grayGdi;
                            ptr[(i * bmpData.Stride) + (j * 3) + 2] = (byte)grayGdi;
                        }
                    }
                }
                bitmap.UnlockBits(bmpData);
                bitmap.Save(outputFilePath, ImageFormat.Jpeg);
            }
            var image = outputFilePath.Replace(@"d:\pacs", "");
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }
    private static string ConvertDicomToImage161(DicomFile dicomFile, string outputFilePath)
    {
        try
        {
            var dpData = DicomPixelData.Create(dicomFile.Dataset);
            var pixelData = PixelDataFactory.Create(dpData, 0);
            var width = pixelData.Width;
            var height = pixelData.Height;

            if (pixelData is GrayscalePixelDataU16 grayData16)
            {
                ushort[] pixels = grayData16.Data;
                ushort maxVal = pixels.Max();
                ushort minVal = pixels.Min();
                double compressFactor = 255.0 / (maxVal - minVal);
                if (maxVal == minVal) compressFactor = 1; // 或全部填入固定灰階值

                Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
                BitmapData bmpData = bitmap.LockBits(new System.Drawing.Rectangle(0, 0, width, height),
                                                     ImageLockMode.WriteOnly,
                                                     bitmap.PixelFormat);
                unsafe
                {
                    byte* ptr = (byte*)bmpData.Scan0;
                    for (var i = 0; i < height; i++)
                    {
                        for (var j = 0; j < width; j++)
                        {
                            var grayGdi = (int)((pixels[i * width + j] - minVal) * compressFactor);
                            //var grayGdi = 255 - (int)((pixels[i * width + j] - minVal) * compressFactor);
                            grayGdi = Math.Clamp(grayGdi, 0, 255); // 確保範圍
                            ptr[(i * bmpData.Stride) + (j * 3)] = (byte)grayGdi;
                            ptr[(i * bmpData.Stride) + (j * 3) + 1] = (byte)grayGdi;
                            ptr[(i * bmpData.Stride) + (j * 3) + 2] = (byte)grayGdi;
                        }
                    }
                }
                bitmap.UnlockBits(bmpData);
                bitmap.Save(outputFilePath, ImageFormat.Jpeg);
            }
            var image = outputFilePath.Replace(@"d:\pacs", "");
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }
    private static string ConvertDicomToImage16(DicomFile dicomFile, string outputFilePath)
    {
        try
        {
            var dpData = DicomPixelData.Create(dicomFile.Dataset);
            var pixelData = PixelDataFactory.Create(dpData, 0);
            var width = pixelData.Width;
            var height = pixelData.Height;

            if (pixelData is GrayscalePixelDataU16 grayData16)
            {
                ushort[] pixels = grayData16.Data;
                ushort maxVal = pixels.Max();
                ushort minVal = pixels.Min();
                double compressFactor = 255.0 / (maxVal - minVal);
                if (maxVal == minVal) compressFactor = 1; // 或全部填入固定灰階值

                Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
                BitmapData bmpData = bitmap.LockBits(new System.Drawing.Rectangle(0, 0, width, height),
                                                     ImageLockMode.WriteOnly,
                                                     bitmap.PixelFormat);
                unsafe
                {
                    byte* ptr = (byte*)bmpData.Scan0;
                    for (var i = 0; i < height; i++)
                    {
                        for (var j = 0; j < width; j++)
                        {
                            var grayGdi = 255 - (int)((pixels[i * width + j] - minVal) * compressFactor);
                            grayGdi = Math.Clamp(grayGdi, 0, 255); // 確保範圍
                            ptr[(i * bmpData.Stride) + (j * 3)] = (byte)grayGdi;
                            ptr[(i * bmpData.Stride) + (j * 3) + 1] = (byte)grayGdi;
                            ptr[(i * bmpData.Stride) + (j * 3) + 2] = (byte)grayGdi;
                        }
                    }
                }
                bitmap.UnlockBits(bmpData);
                bitmap.Save(outputFilePath, ImageFormat.Jpeg);
            }
            var image = outputFilePath.Replace(@"d:\pacs", "");
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }
    private static string ConvertDicomToImage24(string dcmFile, string outputFilePath)
    {
        try
        {
            var dcmtkExeName = Path.Combine(SystemConfig.DcmtkPath, "dcm2img.exe");
            if(!File.Exists(dcmtkExeName)) return null; 

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = dcmtkExeName, // 替換為你的執行檔路徑
                    Arguments = $"{dcmFile} {outputFilePath}",   // 若有參數可加在這裡
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.OutputDataReceived += (sender, e) => { if (e.Data != null) Console.WriteLine(e.Data); };
            process.ErrorDataReceived += (sender, e) => { if (e.Data != null) Console.Error.WriteLine(e.Data); };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();
            System.Diagnostics.Debug.WriteLine("✅ JPEG 2000 DICOM 已成功轉換為JPG");
            var image = outputFilePath.Replace(@"d:\pacs", "");
            return image;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ 錯誤：{ex}");
            return null;
        }
    }
}