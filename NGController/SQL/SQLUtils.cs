using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using NLog;
using NGController.Services;
using NGController.Logging;

namespace NGController.SQL
{
    public static class SQLUtils
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();


        private static string GetSqlDataType(Type propertyType)
        {
            if (propertyType == typeof(bool))
                return "boolean";
            else if (propertyType == typeof(sbyte) || propertyType == typeof(byte) || propertyType == typeof(short) || propertyType == typeof(ushort))
                return "smallint";
            else if (propertyType == typeof(int) || propertyType == typeof(uint))
                return "int";
            else if (propertyType == typeof(long) || propertyType == typeof(ulong) || propertyType == typeof(ulong?) || propertyType == typeof(long?))
                return "bigint";
            else if (propertyType == typeof(float))
                return "double precision";
            else if (propertyType == typeof(decimal))
                return "numeric";
            else if (propertyType == typeof(char) || propertyType == typeof(string) || propertyType == typeof(char[]))
                return "text";
            else if (propertyType == typeof(DateTime))
                return "timestamp without time zone";
            else if (propertyType == typeof(TimeSpan))
                return "interval";
            else if (propertyType == typeof(byte[]))
                return "bytea";
            else if (propertyType == typeof(Guid))
                return "uuid";
            else if (propertyType == typeof(object))
                return "json";
            else
                throw new NotImplementedException($"Type {propertyType} not implemented as a valid SQL type!");
        }

        public static string GenerateCreateTableSql<T>()
        {

            Type type = typeof(T);
            var tableAttribute = type.GetCustomAttributes(typeof(TableAttribute), true).FirstOrDefault() as TableAttribute;

            if (tableAttribute == null)
                throw new Exception("Table doesnt have table annotation!");

            PropertyInfo[] properties = type.GetProperties();
            string createTableSql = $"CREATE TABLE IF NOT EXISTS {tableAttribute.Name} (";
            string PK = string.Empty;

            foreach (PropertyInfo property in properties)
            {
                var foundNotMapped = property.GetCustomAttributes(typeof(NotMappedAttribute), true).FirstOrDefault() as NotMappedAttribute;
                if (foundNotMapped != null)
                    continue;


                string columnName = property.Name;
                string dataType = GetSqlDataType(property.PropertyType);

                var foundColumnAtt = property.GetCustomAttributes(typeof(ColumnAttribute), true).FirstOrDefault() as ColumnAttribute;
                if (foundColumnAtt != null)
                {
                    if (!string.IsNullOrEmpty(foundColumnAtt.Name))
                    {
                        columnName = foundColumnAtt.Name;
                    }

                    if (!string.IsNullOrEmpty(foundColumnAtt.TypeName))
                    {
                        dataType = foundColumnAtt.TypeName;
                    }
                }

                var foundKeyAtt = property.GetCustomAttributes(typeof(KeyAttribute), true).FirstOrDefault() as KeyAttribute;
                
                if(ControllerConfigService.Current.DebugMode) 
                    Log.Info($"SQL Type {dataType} - {columnName} : {foundKeyAtt != null}", LogColor.Orange);


                if (foundKeyAtt != null)
                    PK = property.Name;

                string nullable;
                if (foundKeyAtt == null)
                {
                    nullable = property.PropertyType.IsValueType && Nullable.GetUnderlyingType(property.PropertyType) == null ? "NOT NULL" : "NULL";
                }
                else
                {
                    nullable = "NOT NULL";
                }

                createTableSql += $"\"{columnName}\" {dataType} {nullable}, ";
            }

            if (!string.IsNullOrEmpty(PK))
                createTableSql += $"PRIMARY KEY (\"{PK}\")";


            createTableSql = createTableSql.TrimEnd(',', ' ');
            createTableSql += ")";

            if (ControllerConfigService.Current.DebugMode)
                Log.Info(createTableSql, LogColor.DeepSkyBlue);

            return createTableSql;
        }


    }
}
