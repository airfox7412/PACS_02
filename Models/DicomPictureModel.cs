using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace Api.Models
{
    /// <summary>
    /// 影像圖檔
    /// </summary>
    public partial class DicomPictureModel {

        [Key]
        [Required()]
        public int Id { get; set; }

        [StringLength(15)]
        public string StudyId { get; set; }

        [StringLength(255)]
        public string Image { get; set; }
    }

    /// <summary>
    /// DicomFileModel
    /// </summary>
    public class DicomFileModel
    {
        /// <summary>
        /// 上傳檔案
        /// </summary>
        public IList<IFormFile> Files { get; set; }
    }
}
