"""探索ManicTime数据库结构"""
import sqlite3
import os

db_path = os.path.expanduser("~/AppData/Local/Finkit/ManicTime/ManicTimeCore.db")

try:
    conn = sqlite3.connect(db_path)
    cursor = conn.cursor()

    # 获取所有表名
    cursor.execute("SELECT name FROM sqlite_master WHERE type='table';")
    tables = cursor.fetchall()

    print("=== ManicTime核心数据库表 ===")
    for table in tables:
        print(f"\n表名: {table[0]}")

        # 获取表结构
        cursor.execute(f"PRAGMA table_info({table[0]})")
        columns = cursor.fetchall()
        print("字段:")
        for col in columns:
            print(f"  - {col[1]} ({col[2]})")

        # 获取记录数
        cursor.execute(f"SELECT COUNT(*) FROM {table[0]}")
        count = cursor.fetchone()[0]
        print(f"记录数: {count}")

    conn.close()

except Exception as e:
    print(f"错误: {e}")
