namespace Ozakboy.Mail
{
    /// <summary>
    /// 收件人。
    /// A mail recipient.
    /// </summary>
    public class MailInfo
    {
        /// <summary>
        /// 建立空的收件人,位址與名稱皆為空字串。
        /// Creates an empty recipient whose address and name are both empty strings.
        /// </summary>
        public MailInfo() { }

        /// <summary>
        /// 以電子郵件位址建立收件人,名稱留空。
        /// Creates a recipient from an email address, leaving the display name empty.
        /// </summary>
        /// <param name="_Address">收件人位址。Recipient address.</param>
        public MailInfo(string _Address)
        {
            this.Address = _Address;
            this.Name = string.Empty;
        }

        /// <summary>
        /// 以電子郵件位址與顯示名稱建立收件人。
        /// Creates a recipient from an email address and a display name.
        /// </summary>
        /// <param name="_Address">收件人位址。Recipient address.</param>
        /// <param name="_Name">收件人顯示名稱。Recipient display name.</param>
        public MailInfo(string _Address, string _Name)
        {
            this.Address = _Address;
            this.Name = _Name;
        }

        /// <summary>
        /// 收件人位置。
        /// Recipient email address.
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// 收件者名稱  可以不給。
        /// Recipient display name; optional.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }
}
