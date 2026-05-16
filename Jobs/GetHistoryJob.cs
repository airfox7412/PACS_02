using System;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http.Headers;
using System.Net.Http;
using Api.Repositories;
using Api.Library;
using Api.Models;
using Api.Entities;
using Quartz;
using NLog;

namespace Api.Jobs;

/// <summary>
/// 取得歷史資料
/// </summary>
public class GetHistoryJob : IJob
{
    private static Logger Logger => LogManager.GetCurrentClassLogger();
    private static readonly string HistoryUrl = SystemConfig.HistoryUrl;

    private static async Task<HistoryListModel> GetHistory(string id)
    {
        try
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(HistoryUrl);
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/text"));
            var apiUrl = string.Format("API/Mgt/GetHistoryPacsReport?patientId=" + id);
            var response = await client.GetAsync(apiUrl);
            //logger.Debug(response);
            if (!response.IsSuccessStatusCode) return null;
            var result = await response.Content.ReadAsAsync<HistoryListModel>();
            return result;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// 檢查是否變更狀態
    /// </summary>
    /// <param name="context"></param>
    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            var pdRep = new PatientDetailRepository();
            var edRep = new ExamDataRepository();
            var pmRep = new PatientMainRepository();
            var dpRep = new DicomPictureRepository();
            var pmDatas = pmRep.DataSet.Where(c => c.OtherPatientId != "Y").ToList();
            foreach (var pmItem in pmDatas)
            {
                var model = await GetHistory(pmItem.PatientId);
                if (model == null) continue;

                if (model.Count > 0)
                {
                    foreach (var item in model.Items)
                    {
                        //檢查明細檔
                        try
                        {
                            var pd = pdRep.DataSet.FirstOrDefault(c => c.AccessionNumber == item.AccessionNum);
                            if (pd == null)
                            {
                                //logger.Info($"有病患資料=>{pmItem.PatientID}");
                                var pdmodel = new PatientDetail
                                {
                                    StudyId = item.AccessionNum,
                                    AccessionNumber = item.AccessionNum,
                                    PatientId = item.PatientId,
                                    SeriesNumber = 0,
                                    StudyDate = item.StudyDateTime.Date,
                                    StudyTime = item.StudyDateTime.TimeOfDay,
                                    ContentDate = item.ReportUpdataTm.Date,
                                    ContentTime = item.ReportUpdataTm.TimeOfDay,
                                    Modality = item.Modality,
                                    BodyPartExamined = item.ItemNm,
                                    Status = "Y"
                                };
                                await pdRep.InsertAsync(pdmodel);
                                Logger.Info($"增加歷史檢查:{item.PatientId}");
                            }
                        }
                        catch
                        {
                            // ignored
                        }

                        //報告檔
                        try
                        {
                            var edData = edRep.DataSet.FirstOrDefault(c => c.StudyId == item.AccessionNum);
                            if (edData == null)
                            {
                                var edmodel = new ExamData
                                {
                                    StudyId = item.AccessionNum,
                                    ExamDateTime = item.ReportFinishTm,
                                    Memo1 = item.TextCh,
                                    English = item.TextEn,
                                    Recommand = item.RecommendReport
                                };
                                await edRep.InsertAsync(edmodel);
                                //logger.Info($"增加歷史報告:{pmItem.PatientID}");
                            }
                            else
                            {
                                if (edData.Memo1 == null)
                                {
                                    edData.Memo1 = item.TextCh;
                                    edData.English = item.TextEn;
                                    edData.Recommand = item.RecommendReport;
                                    await edRep.UpdateAsync(edData);
                                    Logger.Info($"更新歷史報告:{pmItem.PatientId}");
                                }
                            }
                        }
                        catch
                        {
                            // ignored
                        }

                        foreach (var image in item.Thumbnails)
                        {
                            var imgUrl = image.Replace("http://hms.leaderclinic.com.tw/API/Mgt/GetThumbnails?1=1&fileName=", "").Trim();
                            var dp = dpRep.DataSet.FirstOrDefault(c => c.Image == imgUrl);
                            if (dp == null)
                            {
                                var dpdata = new DicomPicture
                                {
                                    StudyId = item.AccessionNum,
                                    Image = imgUrl
                                };
                                dpRep.Insert(dpdata);
                                Logger.Info($"新增圖片=>{dpdata.Image}");
                            }
                        }
                    }
                    pmItem.OtherPatientId = "Y";
                    await pmRep.UpdateAsync(pmItem);
                }
            }

            Logger.Info("檢查結束");
        }
        catch (Exception ex)
        {
            Logger.Error($"檢查歷史資料錯誤: {ex}");
        }
    }
}