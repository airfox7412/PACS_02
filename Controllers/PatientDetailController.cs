using Database.Core;
using Database.Core.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Api.Entities;
using Api.Library;
using Api.Models;
using Api.Repositories;
using Mapster;
using ZXing.Common;
using ZXing;
using ZXing.QrCode;
using ZXing.ZKWeb;

namespace Api.Controllers;

/// <summary>
/// 病患檢查明細檔
/// </summary>
[Authorize]
public class PatientDetailController : ModelControllerBase<PatientDetailRepository, PatientDetail, PatientDetailModel, PatientDetailModel, PatientDetailModel>
{
    /// <summary>
    /// ToModel
    /// </summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    protected override PatientDetailModel ToModel(PatientDetail entity)
    {
        var model = entity.Adapt<PatientDetailModel>();
        return model;
    }

    /// <summary>
    /// ToReadModel
    /// </summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    private static ExamDataReadModel ToReadModel(PatientDetail entity)
    {
        var pdRep = new PatientDetailRepository();
        var edRep = new ExamDataRepository(pdRep);
        var edData = edRep.DataSet.FirstOrDefault(c => c.StudyId == entity.AccessionNumber);
        if (edData == null) return null;

        var chnReport = edData.Memo1;
        var engReport = edData.English;
        var recommendReport = edData.Recommand;
        var reportUpdataTm = edData.ExamDateTime?.ToString("yyyy-MM-dd");
        var reportFinishTm = edData.ExamDateTime?.ToString("yyyy-MM-dd HH:mm:ss");

        var model = new ExamDataReadModel
        {
            AccessionNum = entity.AccessionNumber,
            PatientId = entity.PatientId,
            Lines = "1",
            TextType = "1", //1診斷,2建議
            TextCh = chnReport,
            TextEn = engReport,
            ReportUpdataTm = reportUpdataTm,
            ScheduledPerformingPhysician = "林士超", //醫師姓名
            VerificationPhysician = "scott", //醫師帳號
            ReportFinishTm = reportFinishTm,
            RecommendReport = recommendReport
        };
        return model;
    }

    /// <summary>
    /// 新增檢查單號
    /// </summary>
    /// <param name="body"></param>
    /// <returns></returns>
    [HttpPost("/PatientDetail/PostExamine")]
    public async Task<IActionResult> PostExamine([FromForm] ExamineModel body)
    {
        try
        {
            var pd = Repository.DataSet.FirstOrDefault(c => c.AccessionNumber == body.AccessionNo);
            if (pd == null)
            {
                var model = new PatientDetail
                {
                    StudyId = body.StudyId,
                    AccessionNumber = body.AccessionNo,
                    InstanceNumber = body.InstanceNumber,
                    PatientId = body.PatientId,
                    Modality = body.Modality,
                    BodyPartExamined = body.BodyPartExamined,
                    StudyDate = body.StudyDateTime.Date,
                    StudyTime = body.StudyDateTime.TimeOfDay,
                    Status = "N"
                };
                Repository.Insert(model);
            }
            else
            {
                pd.StudyId = body.StudyId;
                pd.AccessionNumber = body.AccessionNo;
                pd.InstanceNumber = body.InstanceNumber;
                pd.PatientId = body.PatientId;
                pd.Modality = body.Modality;
                pd.BodyPartExamined = body.BodyPartExamined;
                pd.StudyDate = body.StudyDateTime.Date;
                pd.StudyTime = body.StudyDateTime.TimeOfDay;
                Repository.Update(pd);
            }

            var edRep = new ExamDataRepository(Repository);
            var edData = edRep.DataSet.FirstOrDefault(c => c.StudyId == body.AccessionNo);
            if (edData == null)
            {
                var edModel = new ExamData
                {
                    StudyId = body.AccessionNo
                };
                edRep.Insert(edModel);
            }
            var dpRep = new DicomPictureRepository();
            if (body.Files == null || body.Files.Count == 0)
            {
                return BadRequest("請上傳至少一個檔案");
            }

            foreach (var file in body.Files)
            {
                var filePath = Path.Combine(SystemConfig.UploadFiles, body.PatientId);
                if (!Directory.Exists(filePath))
                    Directory.CreateDirectory(filePath);
                var jpgFile = Path.GetFileName(file.FileName);
                var filename = Path.Combine(filePath, jpgFile);
                using var stream = new FileStream(filename, FileMode.Create);
                await file.CopyToAsync(stream);
                var image = $"\\{body.PatientId}\\{jpgFile}";
                var pmodel = new DicomPicture
                {
                    StudyId = body.AccessionNo,
                    Image = image
                };

                var dp = dpRep.DataSet.FirstOrDefault(c => c.StudyId == pmodel.StudyId && c.Image == pmodel.Image);
                if (dp == null)
                    await dpRep.InsertAsync(pmodel);
            }
            return Ok("儲存成功");
        }
        catch (Exception ex)
        {
            _ControllerBase<PatientDetailRepository, PatientDetail, PatientDetailModel, PatientDetailModel>.Logger.Error($"PostExamine->{ex.Message}");
            return BadRequest("儲存失敗");
        }
    }

    /// <summary>
    /// 取得報告資料
    /// </summary>
    /// <param name="opts"></param>
    /// <returns></returns>
    [HttpGet("/PatientDetail/ExamReport")]
#if DEBUG
    [AllowAnonymous]
#endif
    public ActionResult<ODataPageResult<ExamDataReadModel>> ExamReport(ODataQueryOptions<PatientDetail> opts)
    {
        var datas = Repository.DataSet.Where(c => c.Status == "Y");
        var pageModels = Repository.GetModelPage(opts, datas, ToReadModel);
        return pageModels;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    [HttpGet("/PatientDetail/ChangeImage")]
    public ActionResult ChangeImage()
    {
        var imgPath = SystemConfig.UploadFiles;
        var dpRep = new DicomPictureRepository(Repository);
        var dpDatas = dpRep.DataSet.ToList();
        foreach (var data in dpDatas)
        {
            var pdData = Repository.DataSet.FirstOrDefault(c => c.StudyId == data.StudyId);
            if (pdData != null)
            {
                var patid = pdData.PatientId;
                var anoid = data.Image;
                var anoPath = imgPath.Replace("UploadFiles\\", "UploadFiles") + anoid;
                var imgName = Path.GetFileName(anoPath);
                var patPath = Path.Combine(imgPath, patid);
                if (!Directory.Exists(patPath))
                    Directory.CreateDirectory(patPath);
                var patPathName = $"{patPath}\\{imgName}";
                if (!System.IO.File.Exists(patPathName))
                {
                    System.IO.File.Copy(anoPath, patPathName);
                }
                System.IO.File.Delete(anoPath);
                System.Diagnostics.Debug.WriteLine($"{anoPath} => {patPathName}");
                var image = $"\\{patid}\\{imgName}";
                data.Image = image;
            }

            dpRep.Update(data);
        }
        return Ok();
    }

    /// <summary>
    /// ReGetHistory
    /// </summary>
    /// <returns></returns>
    [HttpGet("/PatientDetail/ReGetHistory")]
#if DEBUG
    [AllowAnonymous]
#endif
    public IActionResult ReGetHistory()
    {
        var sdate = DateTime.Parse("2025-05-13");
        var pdGroups = Repository.DataSet
            .Where(c => c.StudyDate < sdate.Date)
            .GroupBy(c => c.PatientId);
        var pmRep = new PatientMainRepository();
        foreach (var group in pdGroups)
        {
            var pid = group.Key;
            System.Diagnostics.Debug.WriteLine(group.Key);
            var pm = pmRep.DataSet.FirstOrDefault(c => c.PatientId == pid);
            if (pm != null)
            {
                pm.OtherPatientId = "N";
                pmRep.Update(pm);
            }
        }
        return Ok();
    }

    /// <summary>
    /// GetQrcode
    /// </summary>
    /// <param name="accessionNo"></param>
    /// <returns></returns>
    [HttpGet("/PatientDetail/GetQrcode")]
#if DEBUG
    [AllowAnonymous]
#endif
    public IActionResult GetQrcode(string accessionNo)
    {
        var pd = Repository.DataSet.FirstOrDefault(c => c.AccessionNumber == accessionNo);
        if (pd != null)
        {
            // ReSharper disable once StringLiteralTypo
            var qrText = $"{SystemConfig.WebSite}?Org=tsch&AccessionNo={pd.AccessionNumber}";
            try
            {
                const int height = 300;
                const int width = 300;
                var w = new QRCodeWriter();
                var b = w.encode(qrText, BarcodeFormat.QR_CODE, width, height);
                var zzb = new BarcodeWriter
                {
                    Options = new EncodingOptions()
                    {
                        Margin = 0,
                    }
                };
                var b2 = zzb.Write(b);
                var bytes = BitmapToArray(b2);
                return File(bytes, "image/png");
            }
            catch (Exception ex)
            {
                return BadRequest($"生成 QR Code 失敗: {ex.Message}");
            }

        }
        return BadRequest();
    }
    private static byte[] BitmapToArray(System.DrawingCore.Bitmap bmp)
    {
        using var stream = new MemoryStream();
        bmp.Save(stream, System.DrawingCore.Imaging.ImageFormat.Png);
        var byteArray = stream.GetBuffer();
        return byteArray;
    }
    ///// <summary>
    ///// Dicom to ReportList and JPG
    ///// </summary>
    ///// <returns></returns>
    //[HttpGet("/PatientDetail/GenList")]
    //public IActionResult GenList()
    //{
    //    var pmRep = new PatientMainRepository(Repository);
    //    var edRep = new ExamDataRepository(Repository);
    //    var dpRep = new DicomPictureRepository(Repository);

    //    var ufPath = Path.Combine(SystemConfig.UploadFiles,"dicoms");
    //    var bakPath = Path.Combine(SystemConfig.PacsFiles, "BackUp");

    //    DirectoryInfo root = new DirectoryInfo(ufPath);
    //    foreach (FileInfo f in root.GetFiles()) //遍歷文件夾下的每個文件
    //    {
    //        if (f.Name.Contains(".dcm") || f.Extension.ToLower() == "")
    //        {
    //            string filename = Path.Combine(ufPath, f.Name);
    //            string bakname = Path.Combine(bakPath, f.Name);
    //            System.IO.File.Copy(filename, bakname);
    //            //獲取dicom圖像對象
    //            var dicomFile = DicomFile.Open(filename);
    //            var InstitutionName = dicomFile.Dataset.GetString(DicomTag.InstitutionName);
    //            var PatientName = dicomFile.Dataset.GetString(DicomTag.PatientName);
    //            var pbDate = dicomFile.Dataset.GetString(DicomTag.PatientBirthDate);
    //            var PatientBirthDate = $"{pbDate.Substring(0, 4)}/{pbDate.Substring(4, 2)}/{pbDate.Substring(6, 2)}";
    //            var PatientSex = dicomFile.Dataset.GetString(DicomTag.PatientSex);
    //            var OtherPatientID = "";// dicomFile.Dataset.GetString(DicomTag.OtherPatientNames);
    //            var PatientID = dicomFile.Dataset.GetString(DicomTag.PatientID);
    //            var sDate = dicomFile.Dataset.GetString(DicomTag.StudyDate);
    //            var StudyDate = $"{sDate.Substring(0, 4)}/{sDate.Substring(4, 2)}/{sDate.Substring(6, 2)}";
    //            var sTime = dicomFile.Dataset.GetString(DicomTag.StudyTime);
    //            var StudyTime = $"{sTime.Substring(0, 2)}:{sTime.Substring(2, 2)}:{sTime.Substring(4, 2)}";
    //            var SeriesNumber = dicomFile.Dataset.GetString(DicomTag.SeriesNumber);
    //            var Modality = dicomFile.Dataset.GetString(DicomTag.Modality);
    //            var BodyPartExamined = dicomFile.Dataset.GetString(DicomTag.BodyPartExamined);
    //            var InstanceNumber = dicomFile.Dataset.GetString(DicomTag.InstanceNumber);
    //            var AdditionalPatientHistory = dicomFile.Dataset.GetString(DicomTag.AdditionalPatientHistory);
    //            var AccessionNumber = dicomFile.Dataset.GetString(DicomTag.AccessionNumber);
    //            var StudyID = AccessionNumber;
    //            var model = new PatientDetail
    //            {
    //                InstitutionName = dicomFile.Dataset.GetString(DicomTag.InstitutionName),
    //                PatientID = dicomFile.Dataset.GetString(DicomTag.PatientID),
    //                StudyDate = DateTime.Parse(StudyDate),
    //                StudyTime = DateTime.Parse(StudyTime).TimeOfDay,
    //                SeriesNumber = int.Parse(SeriesNumber),
    //                Modality = Modality,
    //                BodyPartExamined = BodyPartExamined,
    //                InstanceNumber = sbyte.Parse(InstanceNumber),
    //                AdditionalPatientHistory = AdditionalPatientHistory,
    //                AccessionNumber = AccessionNumber,
    //                StudyID = StudyID
    //            };
    //            //PatientMain
    //            var pm = pmRep.DataSet.FirstOrDefault(c => c.PatientID == model.PatientID);
    //            var pmmodel = new PatientMain
    //            {
    //                PatientID = model.PatientID,
    //                PatientName = PatientName,
    //                PatientBirthDate = DateTime.Parse(PatientBirthDate),
    //                PatientSex = PatientSex,
    //                OtherPatientID = OtherPatientID
    //            };
    //            if (pm == null)
    //                pmRep.Insert(pmmodel);
    //            //ExamData
    //            var pd = Repository.DataSet.FirstOrDefault(c => c.AccessionNumber == model.AccessionNumber);
    //            if(pd == null)
    //                Repository.Insert(model);

    //            var edmodel = new ExamData();
    //            edmodel.StudyID = model.AccessionNumber;
    //            var ed = edRep.DataSet.FirstOrDefault(c => c.StudyID == model.AccessionNumber);
    //            if (ed == null)
    //                edRep.Insert(edmodel);

    //            var jpgPath = Path.Combine(SystemConfig.PacsFiles, PatientID);
    //            if (!Directory.Exists(jpgPath))
    //                Directory.CreateDirectory(jpgPath);
    //            var jpgPathName = Path.Combine(jpgPath, $"{model.AccessionNumber}.jpg");
    //            var image = ConvertDicomToImage(dicomFile, jpgPathName);
    //            // 手動釋放資源
    //            dicomFile = null;
    //            GC.Collect(); // 強制垃圾回收
    //            System.IO.File.Delete(filename);
    //            //DicomPicture
    //            if (image != null)
    //            {
    //                var dp = dpRep.DataSet.FirstOrDefault(c => c.StudyID == model.AccessionNumber &&
    //                    c.Image == image);
    //                if (dp == null)
    //                {
    //                    var dpmodel = new DicomPicture
    //                    {
    //                        StudyID = model.StudyID,
    //                        Image = image
    //                    };
    //                    dpRep.Insert(dpmodel);
    //                }
    //            }
    //        }
    //    }
    //    return Ok();
    //}
    //private static string ConvertDicomToImage(DicomFile dicomFile, string outputFilePath)
    //{
    //    try
    //    {
    //        var pData = DicomPixelData.Create(dicomFile.Dataset);
    //        var frame = pData.GetFrame(0);

    //        int width = dicomFile.Dataset.Get<int>(DicomTag.Columns);
    //        int height = dicomFile.Dataset.Get<int>(DicomTag.Rows);
    //        var pixelData = PixelDataFactory.Create(pData, 0);
    //        if (pixelData is GrayscalePixelDataU8 grayData8)
    //        {
    //            byte[] pixels = grayData8.Data;
    //            ushort maxVal = pixels.Max();
    //            ushort minVal = pixels.Min();
    //            double compressFactor = 255.0 / (maxVal - minVal);

    //            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
    //            BitmapData bmpData = bitmap.LockBits(new Rectangle(0, 0, width, height),
    //                                                 ImageLockMode.WriteOnly,
    //                                                 bitmap.PixelFormat);
    //            unsafe
    //            {
    //                byte* ptr = (byte*)bmpData.Scan0;
    //                for (int i = 0; i < height; i++)
    //                {
    //                    for (int j = 0; j < width; j++)
    //                    {
    //                        int grayGDI = (int)((pixels[i * width + j] - minVal) * compressFactor);
    //                        grayGDI = Math.Clamp(grayGDI, 0, 255); // 確保範圍
    //                        ptr[(i * bmpData.Stride) + (j * 3)] = (byte)grayGDI;
    //                        ptr[(i * bmpData.Stride) + (j * 3) + 1] = (byte)grayGDI;
    //                        ptr[(i * bmpData.Stride) + (j * 3) + 2] = (byte)grayGDI;
    //                    }
    //                }
    //            }
    //            bitmap.UnlockBits(bmpData);
    //            bitmap.Save(outputFilePath, ImageFormat.Jpeg);
    //        }
    //        else if (pixelData is GrayscalePixelDataU16 grayData16)
    //        {
    //            ushort[] pixels = grayData16.Data;
    //            ushort maxVal = pixels.Max();
    //            ushort minVal = pixels.Min();
    //            double compressFactor = 255.0 / (maxVal - minVal);

    //            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
    //            BitmapData bmpData = bitmap.LockBits(new Rectangle(0, 0, width, height),
    //                                                 ImageLockMode.WriteOnly,
    //                                                 bitmap.PixelFormat);
    //            unsafe
    //            {
    //                byte* ptr = (byte*)bmpData.Scan0;
    //                for (int i = 0; i < height; i++)
    //                {
    //                    for (int j = 0; j < width; j++)
    //                    {
    //                        int grayGDI = (int)((pixels[i * width + j] - minVal) * compressFactor);
    //                        grayGDI = Math.Clamp(grayGDI, 0, 255); // 確保範圍
    //                        ptr[(i * bmpData.Stride) + (j * 3)] = (byte)grayGDI;
    //                        ptr[(i * bmpData.Stride) + (j * 3) + 1] = (byte)grayGDI;
    //                        ptr[(i * bmpData.Stride) + (j * 3) + 2] = (byte)grayGDI;
    //                    }
    //                }
    //            }
    //            bitmap.UnlockBits(bmpData);
    //            bitmap.Save(outputFilePath, ImageFormat.Jpeg);
    //        }
    //        var image = outputFilePath.Replace(@"d:\pacs", "");
    //        return image;
    //    }
    //    catch (Exception ex)
    //    {
    //        return null;
    //    }
    //}

    ///// <summary>
    ///// Convert the byte data retrieved from DCM file to Image
    ///// </summary>
    ///// <param name="dicomFile"></param>
    ///// <param name="filename"></param>
    ///// <returns></returns>
    //private void ConvertDicom2Jpg(DicomFile dicomFile, string filename)
    //{
    //    var PatientID = dicomFile.Dataset.GetString(DicomTag.PatientID);
    //    // parameters
    //    var dcmDataSet = dicomFile.Dataset;
    //    var dcmImage = new DicomImage(dcmDataSet, 0);
    //    int height = dcmImage.Height;
    //    int width = dcmImage.Width;
    //    // raw data
    //    var header = DicomPixelData.Create(dcmDataSet);
    //    var pixelData = PixelDataFactory.Create(header, 0);
    //    if (pixelData is GrayscalePixelDataU16)
    //    {
    //        System.Drawing.Color c = System.Drawing.Color.Empty;
    //        ushort[] pixels = ((GrayscalePixelDataU16)pixelData).Data;
    //        ushort maxVal = pixels.Max();
    //        ushort minVal = pixels.Min();
    //        double compressFactor = byte.MaxValue / (double)(maxVal - minVal) - 0.00000000001;
    //        Bitmap bitmap = new Bitmap(width, height);
    //        for (int i = 0; i < height; ++i)
    //        {
    //            for (int j = 0; j < width; ++j)
    //            {
    //                int grayGDI;
    //                double gray = pixels[i * width + j];
    //                grayGDI = (int)(gray * compressFactor);
    //                if (grayGDI > 255)
    //                    grayGDI = 255;
    //                c = System.Drawing.Color.FromArgb(grayGDI, grayGDI, grayGDI);
    //                bitmap.SetPixel(j, i, c);
    //            }
    //        }
    //        if (!Directory.Exists($@"D:\pacs\{PatientID}"))
    //            Directory.CreateDirectory($@"D:\pacs\{PatientID}");
    //        bitmap.Save($@"D:\pacs\{PatientID}\{filename}.jpg", System.Drawing.Imaging.ImageFormat.Jpeg);
    //    }
    //    else if (pixelData is GrayscalePixelDataU8)
    //    {
    //        System.Drawing.Color c = System.Drawing.Color.Empty;
    //        var pixels = ((GrayscalePixelDataU8)pixelData).Data;
    //        ushort maxVal = pixels.Max();
    //        ushort minVal = pixels.Min();
    //        double compressFactor = byte.MaxValue / (double)(maxVal - minVal) - 0.00000000001;
    //        Bitmap bitmap = new Bitmap(width, height);
    //        for (int i = 0; i < height; ++i)
    //        {
    //            for (int j = 0; j < width; ++j)
    //            {
    //                int grayGDI;
    //                double gray = pixels[i * width + j];
    //                grayGDI = (int)(gray * compressFactor);
    //                if (grayGDI > 255)
    //                    grayGDI = 255;
    //                c = System.Drawing.Color.FromArgb(grayGDI, grayGDI, grayGDI);
    //                bitmap.SetPixel(j, i, c);
    //            }
    //        }
    //        bitmap.Save($@"D:\pacs\{PatientID}\{filename}.jpg", System.Drawing.Imaging.ImageFormat.Jpeg);
    //    }
    //}

    /// <summary>
    /// 建構式
    /// </summary>
    /// <param name="auditEventService"></param>
    /// <param name="accessor"></param>
    public PatientDetailController(IAuditEventService auditEventService, IHttpContextAccessor accessor) : base(auditEventService, accessor)
    {
    }
}