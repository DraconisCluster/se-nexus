using FluentMigrator;

namespace NGController.SQL.Migrations
{
    [Migration(2)]
    public class Migration_02 : Migration
    {
        public override void Up()
        {
            Alter.Table("playeridentities").AddColumn("AdminSettings").AsInt32().WithDefaultValue(0);
            Alter.Table("playeridentities").AddColumn("CreativeToolsEnabled").AsBoolean().WithDefaultValue(false);
        }

        public override void Down()
        {
            Delete.Column("AdminSettings").FromTable("playeridentities");
            Delete.Column("CreativeToolsEnabled").FromTable("playeridentities");
        }
    }
}
