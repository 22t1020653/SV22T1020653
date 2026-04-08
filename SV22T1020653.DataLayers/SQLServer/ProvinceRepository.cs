using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.DataDictionary;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020653.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho Tỉnh thành (Province) trên SQL Server
    /// </summary>
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối CSDL</param>
        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ tỉnh thành
        /// </summary>
        /// <returns></returns>
        public async Task<List<Province>> ListAsync()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string sql = "SELECT ProvinceName FROM Provinces ORDER BY ProvinceName";

                var list = await connection.QueryAsync<Province>(sql);
                return list.ToList();
            }
        }
    }
}