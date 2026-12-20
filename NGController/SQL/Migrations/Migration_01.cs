using FluentMigrator;

namespace NGController.SQL.Migrations
{
    [Migration(1)]
    public class Migration_01 : Migration
    {
        public override void Up()
        {
            if (!Schema.Table("playeridentities").Exists())
            {
                Create.Table("playeridentities")
                    .WithColumn("SteamID").AsCustom("numeric(20,0)").NotNullable().PrimaryKey()
                    .WithColumn("IdentityId").AsCustom("bigint").NotNullable()
                    .WithColumn("DiscordID").AsCustom("numeric(20,0)").NotNullable()
                    .WithColumn("DisplayName").AsCustom("text").Nullable()
                    .WithColumn("LastLoginTime").AsCustom("timestamptz").NotNullable()
                    .WithColumn("LastLogoutTime").AsCustom("timestamptz").NotNullable()
                    .WithColumn("DateJoined").AsCustom("timestamptz").NotNullable()
                    .WithColumn("PlayTime").AsCustom("interval").NotNullable()
                    .WithColumn("LastServer").AsCustom("smallint").NotNullable()
                    .WithColumn("PreviousServer").AsCustom("smallint").NotNullable()
                    .WithColumn("OnServer").AsCustom("smallint").NotNullable()
                    .WithColumn("TotalTransfers").AsCustom("bigint").NotNullable()
                    .WithColumn("PlayerData").AsCustom("bytea").Nullable()
                    .WithColumn("CustomData").AsCustom("jsonb").Nullable();
            }

            if (!Schema.Table("factiondiscords").Exists())
            {
                Create.Table("factiondiscords")
                    .WithColumn("FactionID").AsCustom("bigint").NotNullable()
                    .WithColumn("Tag").AsCustom("text").Nullable()
                    .WithColumn("Name").AsCustom("text").Nullable()
                    .WithColumn("FounderID").AsCustom("numeric(20,0)").NotNullable()
                    .WithColumn("FounderDiscordID").AsCustom("numeric(20,0)").NotNullable()
                    .WithColumn("DiscordGuildID").AsCustom("numeric(20,0)").NotNullable()
                    .WithColumn("DiscordChannelID").AsCustom("numeric(20,0)").NotNullable();
            }

        }

        public override void Down()
        {
            Delete.Table("playeridentities");
            Delete.Table("factiondiscords");
        }
    }
}
