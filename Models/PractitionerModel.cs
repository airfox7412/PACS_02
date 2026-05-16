using System;
using System.ComponentModel.DataAnnotations;

namespace Api.Models
{
    /// <summary>
    /// 醫事人員
    /// </summary>
    public partial class PractitionerModel
    {

        /// <summary>
        /// ID
        /// </summary>
        [Key]
        [StringLength(64)]
        public string Id { get; set; }

        /// <summary>
        /// 帳號
        /// </summary>
        [StringLength(50)]
        [Required()]
        public string Account { get; set; }

        /// <summary>
        /// 姓名
        /// </summary>
        [StringLength(50)]
        public string Name { get; set; }

        /// <summary>
        /// 醫師類別
        /// </summary>
        [StringLength(2)]
        public string MedLevel { get; set; }

        /// <summary>
        /// 醫師類別名稱
        /// </summary>
        public string MedLevelName { get; set; }

        /// <summary>
        /// 醫師職別
        /// </summary>
        [StringLength(50)]
        public string Roles { get; set; }

        /// <summary>
        /// 醫療機構代碼
        /// </summary>
        [StringLength(64)]
        public string OrganizationId { get; set; }

        /// <summary>
        /// 科別
        /// </summary>
        [StringLength(2)]
        public string Specialty { get; set; }

        /// <summary>
        /// 電話
        /// </summary>
        [StringLength(30)]
        public string Tel { get; set; }

        /// <summary>
        /// 電子郵件
        /// </summary>
        [StringLength(50)]
        public string Email { get; set; }

        /// <summary>
        /// 性別
        /// </summary>
        [StringLength(7)]
        [Required()]
        public string GenderCode { get; set; }

        /// <summary>
        /// 生日
        /// </summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        [StringLength(100)]
        public string Address { get; set; }

        /// <summary>
        /// 建立時間
        /// </summary>
        public DateTime? CreateTime { get; set; }

        /// <summary>
        /// 建立醫事人員ID
        /// </summary>
        [StringLength(64)]
        public string CreatePractitionerId { get; set; }

        /// <summary>
        /// 最後修改時間
        /// </summary>
        public DateTime? UpdateTime { get; set; }

        /// <summary>
        /// 最後修改醫事人員ID
        /// </summary>
        [StringLength(64)]
        public string UpdatePractitionerId { get; set; }

        /// <summary>
        /// 啟用狀態
        /// </summary>
        public bool? IsActive { get; set; }

        /// <summary>
        /// 是否為管理者
        /// </summary>
        public bool? IsManager { get; set; }

        /// <summary>
        /// 體重
        /// </summary>
        [StringLength(10)]
        public string Weight { get; set; }

        /// <summary>
        /// 最後啟動日期
        /// </summary>
        public DateTime? LastActivityDate { get; set; }
        
        /// <summary>
        /// 密碼
        /// </summary>
        public string Password { get; set; }
        /// <summary>
        /// 卡號
        /// </summary>
        [StringLength(64)]
        public string CardId { get; set; }
        /// <summary>
        /// 醫事卡序號
        /// </summary>
        public string CardNo { get; set; }
    }

    /// <summary>
    /// 醫事人員維護
    /// </summary>
    public class PracModel
    {
        /// <summary>
        /// 身分證號
        /// </summary>
        public string Account { get; set; }
        /// <summary>
        /// 姓名
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// 醫師類別
        /// </summary>
        public string MedLevel { get; set; }
        /// <summary>
        /// 醫師類別名稱
        /// </summary>
        public string MedLevelName { get; set; }
        /// <summary>
        /// 科別
        /// </summary>
        public string Specialty { get; set; }
        /// <summary>
        /// 科別名稱
        /// </summary>
        public string SpecialtyName { get; set; }
        /// <summary>
        /// 電話
        /// </summary>
        public string Tel { get; set; }
        /// <summary>
        /// 電子郵件
        /// </summary>
        public string Email { get; set; }
        /// <summary>
        /// 性別
        /// </summary>
        public string GenderCode { get; set; }
        /// <summary>
        /// 生日
        /// </summary>
        public DateTime? BirthDate { get; set; }
        /// <summary>
        /// 地址
        /// </summary>
        public string Address { get; set; }
        /// <summary>
        /// 體重
        /// </summary>
        public string Weight { get; set; }
    }
}
