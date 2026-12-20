# SQL Server Interview-Focused Q&A Guide (6+ Years .NET Backend)

## Purpose

This is an interview preparation guide, not a complete SQL Server textbook. It contains 116 numbered interview questions with model answers, practical SQL exercises, senior-level follow-up ladders, production scenarios, .NET integration questions, and mock-interview drills.

No document can contain literally every question an interviewer might ask. This guide aims to cover the most commonly tested and high-value areas for a 6+ years .NET backend developer. Interviewers can always vary wording, data models, and scenarios, so practise explaining the reasoning rather than memorising sentences.

## 14-hour interview sprint

| Session | Focus | Time | Required outcome |
| --- | --- | ---: | --- |
| 1 | Fundamentals, data types, constraints, joins | 1.5h | Answer core differences and write joins/aggregates |
| 2 | Subqueries, CTEs, window functions, query problems | 1.5h | Solve ranking, duplicates, top-N-per-group and running totals |
| 3 | Indexes and execution plans | 2h | Explain index choices, seek/scan/lookups and read a plan |
| 4 | Performance tuning and troubleshooting | 2h | Give a structured slow-query investigation and discuss sniffing/statistics |
| 5 | Transactions, isolation, locking, blocking, deadlocks | 2h | Explain concurrency problems and safe fixes |
| 6 | Stored procedures, views, functions, triggers, advanced SQL | 1h | Compare database objects and explain when to use them |
| 7 | SQL with .NET: ADO.NET, Dapper, EF Core | 1h | Explain parameterization, pooling, transactions, N+1 and concurrency |
| 8 | Senior scenarios, rapid-fire and mock interview | 2h | Answer aloud under time pressure and identify weak areas |
| **Total** | | **14h** | **First-pass interview coverage** |

### How to use each session

- 35%: read the question and model answer; close the notes and explain it in your own words.
- 40%: write and execute the related SQL or inspect a real execution plan.
- 25%: answer follow-ups and explain trade-offs as a senior developer.
- Mark each question: **Green** = can answer and demonstrate; **Yellow** = understand but need notes; **Red** = cannot explain or solve yet.
- Spend the final mock-interview session on Red and Yellow items, not rereading everything.

### Interview answer structure

For concept questions, use: **definition → why it matters → trade-off → practical example**. For troubleshooting questions, use: **symptom → evidence to collect → likely causes → safe change → how to verify**. Never invent project metrics or claim sample scenarios as your own experience.

### How detailed should your interview answers be?

The model answers below are written as complete spoken responses rather than keyword-only revision notes. You do not need to memorize them word for word. First understand the idea, then practise giving a clear 30–60 second answer in your own language. For deeper topics such as indexing, execution plans, transactions, and performance tuning, expect follow-up questions and be ready to explain a practical example. If you have not personally handled a scenario in production, explain how you would investigate it instead of presenting the guide's example as your own experience.

---

# SQL Server Interview Prep (6+ Years)

A practical interview-preparation notebook for a 6+ year .NET backend engineer. It combines core SQL Server concepts, query-writing practice, performance and concurrency troubleshooting, .NET data-access scenarios, and senior-level follow-up questions.

**How to use it:** Treat the explanations as a starting point, verify SQL by running it on a SQL Server instance, and practice explaining the trade-offs aloud. The examples are illustrative; do not claim sample incidents or metrics as your own.

**Target:** SQL Server interviews for experienced backend / .NET developer roles. This is interview preparation, not a substitute for production DBA runbooks or version-specific documentation.

Practice schema used throughout:

```sql
Employee(EmpId, Name, Salary, DeptId, ManagerId, HireDate)
Department(DeptId, DeptName)
Orders(OrderId, CustomerId, OrderDate, Amount)
Customer(CustomerId, Name, City)
```

## Part 1: Fundamentals

**Q1. Order of logical query execution?** In SQL Server, the logical processing order is generally `FROM` and `JOIN`, then `WHERE`, `GROUP BY`, `HAVING`, `SELECT`, `DISTINCT`, `ORDER BY`, and finally `TOP` or `OFFSET/FETCH`. This order is important because SQL Server logically filters rows before it creates the SELECT list. For example, a column alias defined in `SELECT` is normally not available in `WHERE`, because `WHERE` is processed earlier, but it can be used in `ORDER BY`. This is the logical order; the optimizer is still free to choose a different physical execution plan.

**Q2. WHERE vs HAVING?** `WHERE` filters individual rows before grouping and aggregation take place. `HAVING` filters the groups after `GROUP BY` has created them, so it is commonly used with aggregate expressions such as `COUNT`, `SUM`, or `AVG`. For example, I would use `WHERE OrderDate >= '20260101'` to filter orders before grouping, and `HAVING SUM(Amount) > 10000` to keep only customers whose total order value exceeds 10,000. As a performance habit, I put ordinary row filters in `WHERE` rather than delaying them until `HAVING`.

**Q3. DELETE vs TRUNCATE vs DROP?** `DELETE` removes selected rows and supports a `WHERE` clause. It logs row-level changes, fires delete triggers, and does not reset an identity value. `TRUNCATE TABLE` removes all rows by deallocating data pages, does not support `WHERE`, does not fire row-level delete triggers, and resets the identity counter; it is still logged and can be rolled back inside a transaction. `DROP TABLE` removes the table object itself, including its data and definition. In an interview, I would add that foreign keys and other dependencies can prevent a truncate or drop, so I check dependencies before choosing the command.


**Q4. UNION vs UNION ALL?** Both operators combine the result sets of two compatible `SELECT` statements. `UNION` removes duplicate rows, which means SQL Server must perform duplicate-elimination work such as a sort or hash operation. `UNION ALL` keeps duplicates and usually performs less work, so I prefer it when the business requirement does not require deduplication. I would not use `UNION` merely to hide duplicates caused by an incorrect join; I would first investigate why the join is producing them.

**Q5. NULL handling traps** In SQL Server, `NULL` represents an unknown or missing value, so it does not behave like an ordinary value in comparisons. For example, `NULL = NULL` does not evaluate to true; it evaluates to unknown, so I use `IS NULL` or `IS NOT NULL` to test for missing values. I am also careful with `NOT IN`, because a `NULL` in the subquery can make the comparison unknown and cause the query to return no rows unexpectedly; `NOT EXISTS` is usually a safer anti-join. Most aggregate functions ignore `NULL` values, while `COUNT(*)` counts rows and `COUNT(ColumnName)` counts only non-NULL values.

```sql
-- Safe anti-join
SELECT c.* FROM Customer c
WHERE NOT EXISTS (SELECT 1 FROM Orders o WHERE o.CustomerId = c.CustomerId);
```

**Q6. IN vs EXISTS vs JOIN?** I use `IN` when I want to compare a value with a list or subquery result, and `EXISTS` when I only need to know whether at least one matching row exists. `NOT EXISTS` is usually safer than `NOT IN` for anti-joins because a `NULL` in the `NOT IN` subquery can make the comparison unknown and unexpectedly return no rows. I use a `JOIN` when I need columns from both tables. SQL Server's optimizer can produce similar semi-join plans for `IN` and `EXISTS`, so I choose based on correct semantics and readability, then verify the actual execution plan.

**Q7. CHAR vs VARCHAR vs NVARCHAR?** `CHAR(n)` stores a fixed-width value and pads shorter values with spaces, while `VARCHAR(n)` stores variable-length data. `NVARCHAR(n)` stores Unicode using UTF-16 code units and is suitable when a column must support multilingual characters. Modern SQL Server also supports UTF-8 collations for `VARCHAR`, so it is not correct to say that every `VARCHAR` column is non-Unicode. I choose the type based on the data and collation requirements, and I make sure application parameter types match the column type to avoid unnecessary implicit conversions.

**Q8. DATETIME vs DATETIME2 vs DATE?** `DATE` stores only a calendar date, so I use it when time-of-day is not required. `DATETIME` is an older type with a narrower date range and fractional-second precision rounded to increments of roughly 3.33 milliseconds. `DATETIME2` has a wider range and configurable precision up to 100 nanoseconds, so it is generally the preferred type for new SQL Server applications. I also avoid wrapping date columns in functions in filters; range predicates are usually more index-friendly.

**Q9. Identity vs Sequence vs GUID?** `IDENTITY` generates numeric values automatically for a column and is simple when one table owns the key. A `SEQUENCE` is a separate database object, so it can generate values for multiple tables and can be requested before inserting a row. A GUID provides a globally unique identifier and can be useful across distributed systems, but random GUIDs used as clustered keys can cause page splits and fragmentation. `NEWSEQUENTIALID()` can reduce that insertion randomness, although key choice should still reflect the application's requirements, index design, and security considerations.


**Q10. What is SARGability?** SARGability means writing a search predicate in a form that allows SQL Server to use an index efficiently to locate qualifying rows. For example, applying `YEAR(OrderDate)` to the indexed column can prevent a straightforward seek, whereas filtering with a start and end date range is usually more SARGable. I look for functions or calculations on indexed columns, leading-wildcard searches, and implicit conversions when tuning a query. A SARGable predicate does not guarantee an index seek; the optimizer still chooses the plan based on estimated cost and selectivity.

```sql
-- Bad: scan
WHERE YEAR(OrderDate) = 2025
-- Good: seek
WHERE OrderDate >= '20250101' AND OrderDate < '20260101'

-- Bad: leading wildcard
WHERE Name LIKE '%son'
```

**Q11. @@IDENTITY vs SCOPE_IDENTITY() vs IDENT_CURRENT?** `SCOPE_IDENTITY()` returns the last identity value generated in the current session and current scope, so it is generally safer immediately after an insert. `@@IDENTITY` returns the last identity generated in the current session across scopes, which means an insert performed by a trigger can change the value it returns. `IDENT_CURRENT('TableName')` returns the last identity value generated for a particular table across all sessions, so it is not safe for identifying the row inserted by the current request. I would also consider the `OUTPUT INSERTED.Id` clause when I need to capture generated values directly from an insert.

**Q12. What does SET NOCOUNT ON do?** `SET NOCOUNT ON` suppresses the row-count messages that SQL Server otherwise sends after statements such as `INSERT`, `UPDATE`, and `DELETE`. It does not stop the statements from executing or prevent me from checking `@@ROWCOUNT` in T-SQL. I commonly place it near the beginning of stored procedures to reduce unnecessary messages between SQL Server and the application, especially when a procedure executes multiple statements.

### Practice queries (fundamentals)

```sql
-- Departments with more than 5 employees
SELECT DeptId, COUNT(*) AS Cnt
FROM Employee GROUP BY DeptId HAVING COUNT(*) > 5;

-- Customers who have never placed an order
SELECT c.Name
FROM Customer c
WHERE NOT EXISTS
(
    SELECT 1
    FROM Orders o
    WHERE o.CustomerId = c.CustomerId
);

-- Duplicate emails
SELECT Email, COUNT(*) FROM Users GROUP BY Email HAVING COUNT(*) > 1;
```

## Part 2: Joins

**Q13. Explain join types.** An `INNER JOIN` returns only rows that have matching values on both sides. A `LEFT JOIN` keeps every row from the left table and returns matching right-side values where available, using `NULL` when there is no match; `RIGHT JOIN` is the reverse, and `FULL OUTER JOIN` keeps unmatched rows from both sides. A `CROSS JOIN` returns every possible combination of rows, while a self-join joins a table to itself, for example to match employees with their managers. `CROSS APPLY` and `OUTER APPLY` are useful when the right-side table expression needs to reference values from the current left-side row.

**Q14. Physical join algorithms?** SQL Server commonly uses Nested Loops, Hash Match, and Merge Join operators. Nested Loops is often efficient when the outer input is small and the inner input can be accessed quickly through an index. Hash Match is commonly useful for larger unsorted inputs, but it needs memory and can spill to `tempdb` if the memory grant is insufficient. Merge Join can be efficient when both inputs are already ordered on the join keys. I do not choose a join algorithm manually as a first step; I inspect the actual plan and check whether row estimates, indexes, and data distribution explain the optimizer's choice.


**Q15. Difference between a filter in ON vs WHERE for a LEFT JOIN?** A condition in the `ON` clause controls which right-side rows are considered a match, while a condition in `WHERE` filters the final joined result. If I put a right-table condition in `WHERE`, rows with no right-side match have `NULL` values and may be removed, effectively making the result behave like an inner join. If I want to keep every customer but attach only orders from a particular date onward, I put the date condition in the `ON` clause. This distinction is a common interview question because moving a predicate can silently change the result.

```sql
SELECT c.Name, o.OrderId
FROM Customer c
LEFT JOIN Orders o ON o.CustomerId = c.CustomerId AND o.OrderDate >= '20250101';
```

**Q16. APPLY example: latest order per customer**

```sql
SELECT c.Name, x.OrderId, x.OrderDate
FROM Customer c
OUTER APPLY (
    SELECT TOP 1 OrderId, OrderDate
    FROM Orders o WHERE o.CustomerId = c.CustomerId
    ORDER BY OrderDate DESC
) x;
```

### Practice queries (joins)

```sql
-- Employees earning more than their manager
SELECT e.Name
FROM Employee e JOIN Employee m ON e.ManagerId = m.EmpId
WHERE e.Salary > m.Salary;

-- Employee with department name, including employees with no department
SELECT e.Name, d.DeptName
FROM Employee e LEFT JOIN Department d ON d.DeptId = e.DeptId;

-- Departments with no employees
SELECT d.DeptName FROM Department d
WHERE NOT EXISTS (SELECT 1 FROM Employee e WHERE e.DeptId = d.DeptId);
```

## Part 3: Keys, Constraints and Indexes

**Q17. Primary key vs unique key?** A primary key uniquely identifies each row and does not allow `NULL` values; a table can have only one primary-key constraint. A table can have multiple unique constraints to enforce uniqueness on other columns or combinations of columns. In SQL Server, a primary key and a unique constraint are both enforced by unique indexes, and both can be clustered or nonclustered depending on the definition and existing indexes. The primary key is the table's main relational identifier, while unique constraints enforce additional business rules such as a unique email address.

**Q18. Clustered vs non-clustered index?** A clustered index defines the order of the table's data at the leaf level of the index, so a table can have only one clustered index. A nonclustered index is a separate B-tree structure that stores its key columns and a row locator to find the base row; the locator is the clustering key for a clustered table or a RID for a heap. Nonclustered indexes can speed up searches and sorting, but they also require storage and maintenance when data changes. I choose indexes based on real query patterns rather than creating them for every column.

**Q19. What makes a good clustered key?** A good clustered key is generally narrow, unique, stable, and preferably increasing for insert-heavy workloads. The reason is that the clustered key is also carried in nonclustered indexes as the row locator, so a wide clustered key increases the size of every nonclustered index. A random key can also cause page splits and fragmentation when new rows are inserted throughout the B-tree. An `INT` or `BIGINT IDENTITY` is often a practical choice, but the final decision depends on data volume, insert patterns, and whether a natural key has important benefits.

**Q20. Heap vs clustered table?** A heap is a table that does not have a clustered index, so its rows are not organized by a clustered key. Nonclustered indexes on a heap use a RID to locate the underlying row. If an update makes a row too large for its current page, SQL Server may move it and leave a forwarding pointer, which can add work to lookups. A heap is not automatically wrong; it can suit staging or append-and-read workloads, but I would review access patterns, update behavior, and forwarded-record activity before deciding whether to add a clustered index.

**Q21. Covering index and INCLUDE columns?** A covering index contains all the columns needed by a particular query, including the columns used for filtering, joining, and returning results. When the index covers the query, SQL Server may be able to return the result directly from the index without performing a Key Lookup to fetch additional columns from the base table. Key columns determine the index's ordering and can support seeks and sorts, while `INCLUDE` columns are stored at the leaf level and do not affect the key order. I add included columns selectively because very wide indexes increase storage and write costs.

```sql
CREATE NONCLUSTERED INDEX IX_Orders_Customer
ON Orders (CustomerId, OrderDate)
INCLUDE (Amount);
```

**Q22. Key lookup: what and how to fix?** A Key Lookup occurs when SQL Server uses a nonclustered index to find qualifying rows but needs additional columns that are not present in that index. It then looks up those columns in the clustered index for each qualifying row. A small number of lookups may be inexpensive, but thousands or millions can become a performance problem. I would first check whether the query really needs all selected columns, then consider a covering index with appropriate `INCLUDE` columns and compare the read and write trade-offs.

**Q23. Seek vs scan?** An Index Seek navigates the index structure to locate a range or set of qualifying keys. An Index Scan or Table Scan reads through the relevant index or table pages to find rows. A scan is not automatically bad: if a query needs a large percentage of the table, scanning can be cheaper than performing many random lookups. I evaluate the number of rows read versus returned, the predicate, index selectivity, and actual I/O rather than assuming every scan must be eliminated.

**Q24. Filtered index?** A filtered index contains only rows that satisfy a `WHERE` predicate, such as active orders or records where a nullable column is not `NULL`. Because it stores fewer rows than a full-table index, it can reduce storage and maintenance and can make a selective query faster. The query predicate must be compatible with the filter for the optimizer to use it, and parameterization can affect whether SQL Server can prove that compatibility. I consider filtered indexes when a workload repeatedly targets a stable subset of a table.

**Q25. Column order in a composite index?** The order of key columns matters because SQL Server can most naturally seek using the leftmost prefix of a composite index. For an index on `(A, B)`, queries filtering by `A` or by both `A` and `B` can generally use the index effectively, while a query filtering only by `B` usually cannot perform a direct seek on that index. A common starting point is to place equality predicates before range predicates, but I also consider joins, sorting, selectivity, included columns, and the complete workload. I validate the design with actual plans and measured reads.

**Q26. Fragmentation: how to detect and fix?**

**Fragmentation in SQL Server** occurs when the logical order of data pages in an index no longer matches their physical order on disk, or when pages contain excessive empty space due to frequent `INSERT`, `UPDATE`, and `DELETE` operations.

Over time, fragmentation degrades performance by forcing SQL Server to read more pages from disk, increasing I/O, CPU usage, and memory consumption in the buffer pool.

```sql
SELECT OBJECT_NAME(ips.object_id) AS tbl, i.name, ips.avg_fragmentation_in_percent, ips.page_count
FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
JOIN sys.indexes i ON i.object_id = ips.object_id AND i.index_id = ips.index_id
WHERE ips.page_count > 1000;
```

Do not use fixed fragmentation percentages as an automatic maintenance policy. Consider page count, page density, workload, storage latency, scan patterns, and whether fragmentation is measurably hurting performance. Reorganize is an online, incremental leaf-level operation; it does not update all index statistics. Rebuild recreates the index and updates its index statistics (with sampling behavior depending on operation/version/options), but can consume substantial CPU, I/O, log space, and locks. Validate the maintenance window and edition/version capabilities.

**Q27. Fill factor?** Fill factor controls how full SQL Server makes the leaf pages when an index is created or rebuilt. A lower fill factor leaves free space on pages, which may reduce page splits for indexes that receive frequent inserts or updates in the middle of the key range. The trade-off is that the index uses more pages, which can increase storage and read I/O. I would not lower fill factor by default; I would first confirm that page splits are a real workload problem and then test an appropriate value.

**Q28. Too many indexes: what is the cost?** Every additional index consumes storage and must be maintained when rows are inserted, updated, or deleted. This can increase transaction duration, logging, backup size, and maintenance time. I review index usage statistics over a representative business cycle and compare overlapping indexes before recommending removal. Missing-index DMV suggestions are useful clues, but they are not complete designs and should be evaluated against existing indexes and the write workload.

**Q29. Columnstore index?** A columnstore index stores data by column rather than by row and applies strong compression. It is designed for analytical workloads that scan and aggregate large amounts of data, and it can use batch-mode processing to improve query performance. It is usually less suitable for workloads dominated by frequent single-row lookups or small updates. In an OLTP system, I would consider it for reporting or analytics tables after checking the update pattern and SQL Server version.

## Part 4: Performance Tuning (the heart of a senior interview)

**Q30. A query was fast yesterday and slow today. What do you do?** A structured answer:

1. Confirm the scope: one query, one parameter set, or the whole server?
2. Check for blocking and waits (`sys.dm_exec_requests`, `sp_WhoIsActive`).
3. Compare the current plan with the previous one (Query Store, plan regression).
4. Check statistics freshness and parameter sniffing.
5. Check recent changes: deployments, data growth, index changes, server config.
6. Fix the root cause (index, rewrite, statistics update, plan forcing as a stopgap).

**Q31. How do you read an execution plan?** I start with the actual execution plan and follow the data flow from the operators that access the tables through joins, filters, sorts, and the final output. I compare estimated row counts with actual row counts because large differences can indicate statistics problems or parameter-sensitive behavior. I also look for expensive repeated Key Lookups, unexpected scans, implicit conversions, spills from Sort or Hash Match operators, and large memory grants. Operator cost percentages are optimizer estimates, so I use them as clues and confirm the problem with logical reads, CPU time, elapsed time, and Query Store history.

**Q32. What is parameter sniffing?** Parameter sniffing occurs when SQL Server compiles a parameterized query using the parameter values available at compilation time and caches the resulting execution plan. If later executions use values with very different data distributions, the cached plan may not be efficient for those values. For example, a plan compiled for a customer with only a few orders may use many lookups and perform poorly for a customer with millions of orders. I first confirm the issue by comparing actual and estimated rows and checking Query Store or plan details; then I evaluate indexing, recompilation, `OPTIMIZE FOR`, branching, or plan forcing based on the workload.

Options:

- `OPTION (RECOMPILE)` for the statement.
- `OPTION (OPTIMIZE FOR (@p = value))` or `OPTIMIZE FOR UNKNOWN`.
- Split into separate procedures or use dynamic SQL for skewed cases.
- Query Store plan forcing.
- Better indexing or statistics.

**Q33. Statistics: what are they and when do they go stale?** Statistics describe the distribution of values in one or more columns and help the optimizer estimate how many rows a predicate will return. Those estimates influence join order, join algorithm, memory grants, and index choices. Statistics can become less representative as data changes, but automatic-update thresholds vary by table size, SQL Server version, and compatibility level. I check modification counters and compare estimated versus actual row counts before updating statistics; using `FULLSCAN` can help in selected cases, but it adds I/O and is not a universal solution.

**Q34. What causes implicit conversion issues?** An implicit conversion happens when SQL Server must convert one expression to another data type to evaluate a comparison or operation. If the conversion is applied to an indexed column, it can make an efficient seek harder or cause a scan, depending on the types and conversion rules. A common application example is sending an `NVARCHAR` parameter for a `VARCHAR` column. I check the execution plan for `CONVERT_IMPLICIT` and make sure the parameter type, length, precision, and scale match the database column where appropriate.

**Q35. Table variable vs temp table?** Both are temporary storage structures, and both use `tempdb` rather than being guaranteed to live only in memory. A temporary table is usually a better choice when the intermediate result contains many rows, needs statistics, or is reused across several steps. A table variable can be convenient for smaller intermediate sets, but its row estimates and indexing capabilities differ by SQL Server version. I choose based on expected row count, query plan quality, and the need for indexes or statistics rather than assuming table variables are always faster.

|  | Temp table (#t) | Table variable (@t) |
| --- | --- | --- |
| Statistics | Yes | No (fixed low row estimate, improved with deferred compilation in 2019+) |
| Indexes | Any, added after creation | Only inline constraints/indexes |
| Transaction rollback | Participates | Not affected by rollback |
| Best for | Larger row counts, joins | Small row counts |

**Q36. Why are scalar UDFs a performance problem?** Traditionally, scalar user-defined functions could execute once for each qualifying row, hide work from the optimizer, and limit parallelism. This can make a query much slower when the function is called across a large result set. SQL Server 2019 introduced scalar UDF inlining for eligible functions under supported compatibility settings, which can allow the optimizer to incorporate the function logic into the calling query. I still inspect the actual plan and test the workload rather than assuming every scalar UDF is slow or will be inlined.

**Q37. Cursors: why avoid them?** A cursor processes rows one at a time, which is often less efficient than a set-based statement that lets SQL Server operate on many rows together. Cursors can also keep resources and locks active for longer, depending on how they are used. I generally prefer joins, window functions, and set-based `UPDATE` or `INSERT` statements. A cursor can still be reasonable when each row genuinely requires sequential procedural work that cannot be expressed cleanly as a set operation, especially for a small result set.

**Q38. Pagination approaches?**

```sql
-- OFFSET/FETCH (simple, slower for deep pages)
SELECT * FROM Orders ORDER BY OrderId
OFFSET 1000 ROWS FETCH NEXT 50 ROWS ONLY;

-- Keyset (fast for deep pages when the ordering key is indexed and stable)
SELECT TOP (50) *
FROM Orders
WHERE OrderId > @LastSeenId
ORDER BY OrderId;

-- If sorting by a non-unique column, use a unique tie-breaker:
SELECT TOP (50) *
FROM Orders
WHERE OrderDate > @LastOrderDate
   OR (OrderDate = @LastOrderDate AND OrderId > @LastOrderId)
ORDER BY OrderDate, OrderId;
```

**Q39. Query Store: what is it and how is it used?** Query Store captures query text, execution plans, and runtime performance history over time, subject to its configuration and retention settings. It helps me identify resource-intensive queries, compare plan changes, and investigate when a query becomes slower after a deployment or data change. It can also force a previously known-good plan as a mitigation for a plan regression. I treat plan forcing as a temporary or carefully monitored fix and still investigate the underlying reason for the regression.

**Q40. Common wait types?** Wait types show what a task is waiting for; they are clues to a bottleneck, not a diagnosis by themselves. I look at the frequency and duration of waits over a representative period and correlate them with the affected queries and workload. Some common examples are:

- `PAGEIOLATCH_*`: waiting on disk reads (memory pressure or missing indexes).
- `LCK_M_*`: blocking.
- `CXPACKET`/`CXCONSUMER`: parallelism.
- `WRITELOG`: transaction log write latency.
- `SOS_SCHEDULER_YIELD`: CPU pressure.
- `ASYNC_NETWORK_IO`: client is slow consuming results (often the app, not SQL).

**Q41. Useful DMVs and tools to know**

```sql
-- Top queries by CPU
SELECT TOP 10 qs.total_worker_time / qs.execution_count AS avg_cpu,
       qs.execution_count, SUBSTRING(st.text, 1, 200) AS query_text
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
ORDER BY avg_cpu DESC;

-- Current blocking
SELECT r.session_id, r.blocking_session_id, r.wait_type, r.wait_time, t.text
FROM sys.dm_exec_requests r
CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) t
WHERE r.blocking_session_id <> 0;
```

Tools: Actual Execution Plan, `SET STATISTICS IO, TIME ON`, Query Store, Extended Events, `sp_WhoIsActive`, Database Engine Tuning Advisor (use cautiously).

**Q42. Quick tuning checklist** When I tune a query, I start by reducing unnecessary work and then validate each change with the actual execution plan and measurements. These are the first areas I review:

- Select only needed columns (avoid `SELECT *`).
- Make predicates SARGable.
- Index join and filter columns; cover hot queries.
- Avoid functions on indexed columns.
- Replace correlated subqueries or scalar UDFs with joins or inline TVFs.
- Batch large modifications (for example 5,000 to 10,000 rows per batch) to limit log growth and locking.
- Check for N+1 patterns from the application.

## Part 5: Window Functions, CTEs and Classic Queries

**Q43. ROW_NUMBER vs RANK vs DENSE_RANK?** These are window functions that assign ranking values within an ordered result set. `ROW_NUMBER()` always assigns a unique sequential number, even when values tie. `RANK()` gives tied rows the same rank and leaves a gap after the tie, while `DENSE_RANK()` gives tied rows the same rank without leaving a gap. For salaries of 100, 100, and 90, the results are `ROW_NUMBER` 1, 2, 3; `RANK` 1, 1, 3; and `DENSE_RANK` 1, 1, 2. I use `DENSE_RANK` when the requirement is the second distinct salary, and `ROW_NUMBER` when I need exactly one row per position.

**Q44. What does PARTITION BY do vs GROUP BY?** `GROUP BY` combines rows into groups and returns one result row per group, unless additional grouping columns are included. `PARTITION BY` is used inside a window function; it divides rows into logical groups for the calculation but keeps the individual rows in the output. For example, `GROUP BY DeptId` can return one average salary per department, while `AVG(Salary) OVER (PARTITION BY DeptId)` returns every employee along with their department's average salary.

**Q45. What are LAG and LEAD?** `LAG()` returns a value from a previous row and `LEAD()` returns a value from a following row within the ordered window. They are useful for comparing the current row with the previous or next event without writing a self-join. For example, I can use `LAG(OrderTotal)` to calculate the difference between this month's sales and the previous month's sales. The `ORDER BY` inside the window is important because it defines what previous and next mean.

**Q46. Default window frame gotcha?** For aggregate window functions that include an `ORDER BY`, SQL Server's default frame is generally a `RANGE` frame from the start of the partition through the current row. With tied ordering values, `RANGE` can include peer rows with the same ordering value, which may produce a running total different from the row-by-row result someone expects. When I need a deterministic row-by-row running total, I specify `ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW` and include a unique tie-breaker in the ordering.

```sql
SELECT OrderId, OrderDate, Amount,
       SUM(Amount) OVER (ORDER BY OrderDate, OrderId
                         ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS RunningTotal
FROM Orders;
```

**Q47. CTE vs subquery vs temp table vs view?** A subquery is an inline query expression, often useful for a small piece of logic within another query. A CTE gives a query a name and can improve readability or support recursion, but a normal CTE is not automatically materialized. A temporary table stores intermediate results in `tempdb`, can have indexes and statistics, and is useful when I need to reuse or inspect intermediate data across multiple steps. A view stores a reusable query definition; an indexed view can materialize results but has additional requirements and write-maintenance costs. I choose based on readability, reuse, row volume, and the execution plan rather than assuming one is always faster.


### Must-practice queries

```sql
-- 1. Second highest salary (also Nth: change the number)
SELECT DISTINCT Salary FROM (
    SELECT Salary, DENSE_RANK() OVER (ORDER BY Salary DESC) AS rk FROM Employee
) x WHERE rk = 2;

-- Without window functions
SELECT MAX(Salary) FROM Employee
WHERE Salary < (SELECT MAX(Salary) FROM Employee);

-- 2. Highest salary per department (top N per group)
SELECT * FROM (
    SELECT *, ROW_NUMBER() OVER (PARTITION BY DeptId ORDER BY Salary DESC) AS rn
    FROM Employee
) x WHERE rn <= 3;

-- 3. Find duplicates
SELECT Email, COUNT(*) FROM Users GROUP BY Email HAVING COUNT(*) > 1;

-- 4. Delete duplicates, keep one
WITH d AS (
    SELECT *, ROW_NUMBER() OVER (PARTITION BY Email ORDER BY UserId) AS rn FROM Users
)
DELETE FROM d WHERE rn > 1;

-- 5. Running total (see Q46)

-- 6. Month-over-month change
SELECT m, Total,
       Total - LAG(Total) OVER (ORDER BY m) AS Change
FROM (
    SELECT DATEFROMPARTS(YEAR(OrderDate), MONTH(OrderDate), 1) AS m, SUM(Amount) AS Total
    FROM Orders GROUP BY DATEFROMPARTS(YEAR(OrderDate), MONTH(OrderDate), 1)
) t;

-- 7. Employees earning above department average
SELECT * FROM (
    SELECT *, AVG(Salary) OVER (PARTITION BY DeptId) AS DeptAvg FROM Employee
) x WHERE Salary > DeptAvg;

-- 8. Gaps and islands (consecutive IDs)
SELECT MIN(Id) AS StartId, MAX(Id) AS EndId FROM (
    SELECT Id, Id - ROW_NUMBER() OVER (ORDER BY Id) AS grp FROM Seq
) x GROUP BY grp;

-- 9. Missing numbers (gaps)
SELECT Id + 1 AS GapStart, NextId - 1 AS GapEnd FROM (
    SELECT Id, LEAD(Id) OVER (ORDER BY Id) AS NextId FROM Seq
) x WHERE NextId - Id > 1;

-- 10. Recursive CTE: employee hierarchy
WITH org AS (
    SELECT EmpId, Name, ManagerId, 0 AS Lvl FROM Employee WHERE ManagerId IS NULL
    UNION ALL
    SELECT e.EmpId, e.Name, e.ManagerId, o.Lvl + 1
    FROM Employee e JOIN org o ON e.ManagerId = o.EmpId
)
SELECT * FROM org OPTION (MAXRECURSION 100);

-- 11a. Top 3 customers by total spend
SELECT TOP (3) c.CustomerId, c.Name, SUM(o.Amount) AS Spend
FROM Customer c
JOIN Orders o ON o.CustomerId = c.CustomerId
GROUP BY c.CustomerId, c.Name
ORDER BY Spend DESC, c.CustomerId;

-- 11b. Customers with orders in at least two consecutive calendar months
WITH CustomerMonths AS
(
    SELECT DISTINCT CustomerId,
           DATEFROMPARTS(YEAR(OrderDate), MONTH(OrderDate), 1) AS OrderMonth
    FROM Orders
),
MonthGroups AS
(
    SELECT CustomerId, OrderMonth,
           DATEADD(MONTH,
                   -ROW_NUMBER() OVER (PARTITION BY CustomerId ORDER BY OrderMonth),
                   OrderMonth) AS Island
    FROM CustomerMonths
)
SELECT CustomerId
FROM MonthGroups
GROUP BY CustomerId, Island
HAVING COUNT(*) >= 2;

-- 12. Pivot: sales per year as columns
SELECT * FROM (
    SELECT CustomerId, YEAR(OrderDate) AS Yr, Amount FROM Orders
) s PIVOT (SUM(Amount) FOR Yr IN ([2024],[2025],[2026])) p;

-- 13. Comma-separated list per group
SELECT DeptId, STRING_AGG(Name, ', ') WITHIN GROUP (ORDER BY Name) AS Names
FROM Employee GROUP BY DeptId;

-- 14. Swap values / conditional update
UPDATE Employee SET Salary = CASE WHEN DeptId = 1 THEN Salary * 1.10 ELSE Salary * 1.05 END;

-- 15. Employees hired in the last 30 days, excluding future dates
SELECT *
FROM Employee
WHERE HireDate >= DATEADD(DAY, -30, GETDATE())
  AND HireDate < GETDATE();
```

## Part 6: Transactions, Isolation and Locking

**Q48. ACID?** ACID describes four properties expected from reliable database transactions. Atomicity means the transaction succeeds as a unit or its changes are rolled back. Consistency means the transaction moves the database from one valid state to another while respecting constraints and rules. Isolation controls how concurrent transactions interact, and durability means committed changes survive a crash, supported by SQL Server's transaction log and write-ahead logging. For example, a bank transfer should debit one account and credit the other as one atomic transaction.

**Q49. Isolation levels and the anomalies they prevent** Isolation levels define what one transaction is allowed to see while other transactions are changing data. A dirty read means reading another transaction's uncommitted changes; a non-repeatable read means reading the same row twice and getting different committed values; and a phantom occurs when repeating a range query returns a different set of rows. The table summarizes which anomalies each SQL Server isolation level prevents. `READ COMMITTED` is the default in a typical SQL Server database, although database options can change the behavior of reads.

| Level | Dirty read | Non-repeatable read | Phantom |
| --- | --- | --- | --- |
| READ UNCOMMITTED | Possible | Possible | Possible |
| READ COMMITTED (default) | Prevented | Possible | Possible |
| REPEATABLE READ | Prevented | Prevented | Possible |
| SERIALIZABLE | Prevented | Prevented | Prevented |
| SNAPSHOT / RCSI | Prevented | Prevented within the versioned read scope | SNAPSHOT: prevented within the transaction snapshot; RCSI: a later statement can see newly committed rows |

**Q50. RCSI vs SNAPSHOT isolation?** Both use row versioning so readers generally avoid taking shared data locks that block writers. RCSI changes `READ COMMITTED` to statement-level versioning database-wide; each statement sees a committed snapshot as of its start. `SNAPSHOT` provides transaction-level consistency and must be enabled and selected for the transaction. Snapshot transactions can fail with update conflicts. Row versions are stored in the version store (in `tempdb`, or the Persistent Version Store when Accelerated Database Recovery is enabled, depending on configuration/version); monitor version-store growth and long-running transactions.

**Q51. Is NOLOCK safe?** `NOLOCK` is equivalent to using the `READ UNCOMMITTED` isolation level for that table reference. It can read uncommitted data that is later rolled back, and under concurrent changes it can miss rows or read rows more than once. It also does not mean that SQL Server takes no locks at all; schema stability locks can still be taken. I avoid using it to fix blocking in business queries because incorrect data is often worse than waiting. If reader-writer blocking is the problem, I would evaluate Read Committed Snapshot Isolation and its version-store costs.

**Q52. Blocking vs deadlock?** Blocking occurs when one session holds a lock that another session needs, so the second session must wait until the first releases it. Blocking can be normal and temporary, but long blocking chains can cause timeouts and poor application responsiveness. A deadlock is a cycle in which two or more sessions each hold a resource the other needs, so none can continue. SQL Server detects the cycle and chooses one transaction as the victim, returning error 1205; I investigate the deadlock graph and add application retry logic for safe operations.

**Q53. How do you diagnose and prevent deadlocks?** I first capture the deadlock graph, usually from the built-in `system_health` Extended Events session or a dedicated Extended Events session. The graph shows the participating sessions, statements, resources, and locks, which helps identify the order in which resources were acquired. Common prevention steps include accessing tables in a consistent order, keeping transactions short, adding useful indexes to reduce the number of locked rows, and avoiding user or network calls while a transaction is open. I also add bounded retry handling for error 1205 in the application, but retries do not replace fixing a recurring deadlock pattern.


**Q54. Lock types and escalation?** SQL Server uses several lock modes, including Shared locks for reading, Exclusive locks for modifications, Update locks during certain update operations, and Intent locks to indicate lower-level locks. Lock escalation is when SQL Server replaces many fine-grained locks with a table-level or partition-level lock to reduce lock-management overhead. Escalation is not triggered by one universal fixed lock count; memory pressure, statement behavior, partitioning, and engine decisions can affect it. I diagnose escalation using Extended Events and lock-related DMVs before changing application queries or escalation settings.

**Q55. Optimistic vs pessimistic concurrency?** Pessimistic concurrency assumes conflicts are likely and uses locks to prevent competing changes while a transaction is in progress. Optimistic concurrency allows users to read without holding long-lived locks and checks at update time whether the row has changed since it was read. In SQL Server and EF Core, a `rowversion` column is commonly used as a concurrency token; EF Core must be configured to treat it as one using `[Timestamp]` or `.IsRowVersion()`. If another transaction changed the row, EF Core raises `DbUpdateConcurrencyException`, and the application must decide whether to reload, merge, retry, or show a conflict to the user.

**Q56. Standard transaction pattern**

```sql
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRAN;
        UPDATE Accounts SET Balance = Balance - 100 WHERE Id = 1;
        UPDATE Accounts SET Balance = Balance + 100 WHERE Id = 2;
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    THROW;
END CATCH;
```

**Q57. RAISERROR vs THROW?** `THROW` is the preferred option for raising or rethrowing errors in modern T-SQL. When used without arguments inside a `CATCH` block, it rethrows the original error with its original details. `RAISERROR` supports message formatting and custom severity/state behavior, so it still appears in older code. For new code, I generally use `THROW` and combine it with `TRY...CATCH` and appropriate transaction handling.

**Q58. What does XACT_ABORT do?** When `SET XACT_ABORT ON` is enabled, many run-time errors cause SQL Server to terminate the statement and roll back the entire active transaction. This helps prevent a transaction from being left partially completed after an error. It is commonly used in stored procedures that perform multiple related changes, often together with `TRY...CATCH`, `IF @@TRANCOUNT > 0 ROLLBACK`, and `THROW`. I still understand the specific error behavior because not every error or compile-time failure follows the same path.

**Q59. Nested transactions?** SQL Server does not create fully independent nested transactions when I issue multiple `BEGIN TRAN` statements. Each `BEGIN TRAN` increments `@@TRANCOUNT`, and each `COMMIT` reduces the count, but the actual commit occurs only when the outermost transaction is committed. A normal `ROLLBACK` rolls back the entire transaction, regardless of the nesting count. If partial rollback is required, I can use a savepoint with `SAVE TRANSACTION`, while remembering that savepoints do not create independent transactions.

## Part 7: Programming Objects

**Q60. Stored procedure vs function?** A stored procedure is used to execute a unit of database work and can return result sets, output parameters, and a return status. It can perform data modifications and use transaction and error-handling logic. A user-defined function returns a scalar value or a table and can be used within queries, but it has restrictions on side effects and data modification. I choose a stored procedure for operations or workflows and a function when reusable calculation or table logic needs to participate in a query.

|  | Stored procedure | Function |
| --- | --- | --- |
| Returns | 0 or more result sets, output params, return code | Scalar value or table |
| Used in SELECT | No | Yes |
| DML on tables | Yes | No (UDFs cannot modify data) |
| Error handling | TRY...CATCH | Limited |
| Plan caching | Yes | Inline TVF behaves like a view |

**Q61. Benefits of stored procedures?** Stored procedures can centralize database logic, reduce the amount of SQL text sent repeatedly by the application, and provide a permission boundary by granting users permission to execute a procedure rather than directly access underlying tables. Parameterized stored procedures can also help prevent SQL injection and allow plan reuse. However, stored procedures are not automatically faster than application-issued parameterized SQL; performance still depends on query design, indexes, parameter values, and execution plans.

**Q62. View vs indexed view?** A regular view stores a query definition, not a separate copy of the result, so SQL Server expands the view definition when it optimizes a query that references it. An indexed view has a unique clustered index, which causes SQL Server to maintain the view's result as underlying data changes. Indexed views can help certain read-heavy aggregation workloads, but they require `SCHEMABINDING`, must follow specific restrictions, and add work to inserts, updates, and deletes. I would test the benefit against the extra write cost before using one.

**Q63. Triggers: types and risks?** SQL Server supports DML triggers such as `AFTER` and `INSTEAD OF` triggers, and DDL triggers for certain schema events. DML triggers can access the `inserted` and `deleted` logical tables to inspect the new and old row versions. A key point is that a trigger fires for the statement, not once per row, so it must handle multiple rows correctly. Triggers can be useful for auditing or enforcing cross-table rules, but hidden execution logic can surprise developers and add latency or recursion risks.

**Q64. Dynamic SQL and injection** Use `sp_executesql` with parameters, not string concatenation, so plans are reused and injection is prevented. Wrap identifiers with `QUOTENAME`.

```sql
EXEC sp_executesql
  N'SELECT * FROM Employee WHERE DeptId = @d',
  N'@d int', @d = 5;
```

**Q65. MERGE: should you use it?** `MERGE` can combine insert, update, and delete logic based on whether source rows match target rows. It can make some synchronization tasks concise, but its concurrency behavior and historical SQL Server issues mean it should be used carefully and tested on the target version. In many OLTP applications, I prefer explicit `UPDATE` and `INSERT` statements inside a transaction with suitable constraints and locking, because the logic is easier to reason about. The important point is to make the operation correct under concurrent requests, not simply to use fewer lines of SQL.

**Q66. OUTPUT clause?** The `OUTPUT` clause returns information about rows affected by an `INSERT`, `UPDATE`, `DELETE`, or `MERGE` statement. It can return values from the `inserted` and `deleted` logical tables, which is useful for capturing generated identity values, recording changes, or returning updated values to the application. For example, after inserting an order, I can use `OUTPUT INSERTED.OrderId` to get the new key without making a separate query that could introduce race conditions.

```sql
INSERT INTO Orders (CustomerId, OrderDate, Amount)
OUTPUT inserted.OrderId
VALUES (1, GETDATE(), 250);
```

**Q67. Temporal tables?** System-versioned temporal tables allow SQL Server to maintain historical versions of rows automatically. The current table stores the latest values, while a history table stores previous versions with system-time period columns. I can query the data as it existed at a point in time using `FOR SYSTEM_TIME AS OF`, which is useful for auditing, troubleshooting, and answering historical questions. I still consider retention, storage growth, and access permissions because history can grow significantly.

**Q68. JSON and XML support?** SQL Server provides built-in features for working with JSON and XML data. For JSON, common functions include `FOR JSON`, `OPENJSON`, `JSON_VALUE`, and `JSON_QUERY`; for XML, SQL Server supports `FOR XML` and XQuery methods. These features are useful when an application needs to store or exchange semi-structured data, but I would not automatically put every attribute into a JSON column. If queries frequently filter on a JSON property, I may use a computed column and index it, depending on the design and version.

## Part 8: Design and Advanced Topics

**Q69. Normal forms?** Normalization organizes relational data to reduce unnecessary duplication and prevent update anomalies. First Normal Form requires values to be atomic at the chosen column level and avoids repeating groups. Second Normal Form removes partial dependencies on part of a composite candidate key, and Third Normal Form removes transitive dependencies so non-key attributes depend on the key, the whole key, and nothing but the key. BCNF is a stronger form in which every determinant is a candidate key. In practical design, I usually aim for a well-normalized OLTP model and denormalize only for a measured reason.

**Q70. When do you denormalize?** I consider denormalization when a measured read workload is expensive because it repeatedly joins or aggregates large amounts of data. Examples include storing a precomputed total, maintaining a reporting summary, or using a dimensional model for analytics. The trade-off is duplicated data and the responsibility to keep it consistent when the source changes. I would explain how the derived data is refreshed, how stale values are handled, and how the design affects writes.

**Q71. OLTP vs OLAP design?** OLTP systems support day-to-day business transactions such as creating orders or updating accounts, so they usually favor normalized schemas, short transactions, and efficient point reads and writes. OLAP systems support analytics and reporting over large data sets, so they often use fact and dimension tables in a star schema and may use columnstore indexes. The two workloads have different optimization goals: OLTP emphasizes concurrency and transaction latency, while OLAP emphasizes scan and aggregation throughput. Many organizations separate them or use reporting replicas/warehouses to reduce impact on transactional systems.

**Q72. Table partitioning: what and why?** Partitioning divides a large table or index into smaller logical partitions based on a partition function, commonly using a date or range column. It can make data lifecycle operations easier, support partition elimination when queries filter on the partition key, and enable sliding-window techniques such as switching old partitions out. Partitioning does not automatically make every query faster; queries that do not filter on the partition key may see little benefit. I treat it mainly as a manageability and large-table design feature and validate its effect on the actual workload.

**Q73. Backup types and recovery models?** SQL Server supports full, differential, and transaction log backups, as well as copy-only backups for specific scenarios. A full backup captures the database; a differential backup captures changes since the most recent full backup; and a log backup captures transaction log records needed to restore to a point in time when using the FULL or BULK_LOGGED recovery model. In SIMPLE recovery, log backups are not supported and point-in-time recovery is not available. To restore, I normally restore the full backup, the latest applicable differential backup, and then the required log backups in sequence, using `NORECOVERY` until the final restore step.

**Q74. High availability options?** Always On Availability Groups provide database-level availability and can support readable secondary replicas, depending on configuration and licensing. Failover Cluster Instances provide instance-level failover and typically rely on shared storage. Log Shipping periodically backs up, copies, and restores transaction logs to a secondary server, with failover generally requiring manual steps. Replication is primarily for distributing data and is not a complete high-availability replacement. Database Mirroring is deprecated, so I would not select it for a new design.

**Q75. Transaction log growing out of control: causes?** A transaction log can keep growing when SQL Server cannot reuse inactive log space. Common reasons include missing log backups in the FULL recovery model, a long-running transaction, replication or availability-group delays, or a large data modification. I check `log_reuse_wait_desc`, log-space usage, active transactions, and the log-backup history to find the reason. I avoid repeatedly shrinking the log because that does not solve the reuse problem and can cause repeated growth; instead, I address the blocker and size the log appropriately for the workload.

**Q76. tempdb contention?** `tempdb` is a shared system database used for temporary tables, sorts, hash operations, row versioning, and other internal work. Under heavy concurrent use, allocation-page contention can appear as `PAGELATCH` waits, while spills and version-store growth can create other forms of pressure. Possible mitigations include configuring multiple appropriately sized tempdb data files, reducing unnecessary temporary-object creation, tuning queries that spill, and considering memory-optimized tempdb metadata where supported. I first identify the specific wait and workload rather than adding files without evidence.

**Q77. Security basics?** I separate SQL Server logins, which provide server-level authentication, from database users, which control access inside a database. I assign permissions through roles and follow least privilege rather than granting broad permissions to application accounts. I use parameterized queries to reduce SQL injection risk, and I understand features such as Transparent Data Encryption for data at rest, Always Encrypted for selected sensitive values, Row-Level Security for row filtering, Dynamic Data Masking for limited display, and auditing for tracking access. Each feature solves a different problem and should be selected based on the threat model.

**Q78. Data compression?** SQL Server supports row and page compression for rowstore tables and indexes. Compression reduces the amount of data stored and can reduce I/O because fewer pages may need to be read, but it uses additional CPU to compress and decompress data. It can be beneficial for large read-heavy tables, but I would test representative data and queries before enabling it broadly. I would also consider the edition/version support and the effect on write-heavy workloads.

**Q79. In-memory OLTP?** In-Memory OLTP is SQL Server's memory-optimized engine for tables and natively compiled stored procedures. It uses different data structures and concurrency techniques to reduce certain locking and latching overheads, and it can help workloads with very high transaction rates or contention. It is not a general-purpose switch that automatically makes a database faster; it introduces design, operational, and feature limitations that must be evaluated. I would first prove that the workload is bottlenecked in an area In-Memory OLTP can address.

## Part 9: SQL Server with .NET (Entity Framework and ADO.NET)

**Q80. What is the N+1 problem and how do you fix it in EF?** The N+1 problem occurs when an application loads a list of parent records with one query and then sends an additional query for each parent's related data. For example, loading 100 customers and then loading each customer's orders separately can result in 101 database round trips. In EF Core, I can address this with a projection that fetches exactly the required data, eager loading with `Include` or `ThenInclude`, or a carefully chosen split query when a large join would create a cartesian explosion. I verify the fix by inspecting the generated SQL and counting database round trips.

**Q81. How do you inspect the SQL EF generates?** In EF Core, I can use `ToQueryString()` to inspect the SQL for an IQueryable before it is executed, and configure logging with `LogTo` to capture commands at runtime. For production investigation, I can use Extended Events or another approved tracing method to capture the actual statement and parameter information. I then reproduce the query in SQL Server Management Studio with representative parameters and inspect its actual execution plan and I/O statistics. I avoid relying only on the SQL text because parameter values and runtime conditions can change performance.

**Q82. AsNoTracking and when to use it?** EF Core tracks entities by default so it can detect changes and persist them later through `SaveChanges`. For read-only queries, `AsNoTracking()` disables that change tracking and can reduce memory use and CPU, especially when many entities are returned. I use it for read-only list, search, and reporting endpoints where I do not plan to update the loaded entities. If I need to update an entity, I either use tracking or attach and manage the update explicitly.

**Q83. Common EF performance mistakes** EF Core makes data access easier, but it does not remove the need to understand the SQL it generates. A common mistake is accidentally moving filtering to the application, loading more columns or related entities than an endpoint needs, or executing many small database calls. I review the generated SQL and query count, project only the required fields, batch writes where appropriate, and make sure the database has indexes that support the actual predicates and joins. Common examples include:

- Calling `ToList()` before `Where` (filters in memory).
- Loading entire entities when a few columns are needed.
- Using `Contains` with huge lists.
- Saving in loops (batch with `AddRange`, or bulk libraries).
- Missing indexes on foreign keys and filter columns.

**Q84. Concurrency in EF Core?** For optimistic concurrency, I can add a SQL Server `rowversion` column and configure it as a concurrency token using `[Timestamp]` or `.IsRowVersion()`. EF Core then includes the original rowversion in the `UPDATE` or `DELETE` predicate. If another transaction has changed the row, the predicate affects zero rows and EF Core raises `DbUpdateConcurrencyException`. The application must decide whether to reload the latest data, merge the user's changes, retry a safe operation, or report a conflict rather than silently overwriting someone else's update.

**Q85. ADO.NET best practices?** I use `using` or `await using` so connections, commands, and readers are disposed reliably and returned to the connection pool. I parameterize every user-supplied value, and I specify parameter types and sizes where appropriate so SQL Server receives predictable metadata. I use asynchronous APIs for I/O-bound application paths when that fits the application's execution model, set sensible command timeouts, and handle exceptions without leaking sensitive details. For large bulk loads, I consider `SqlBulkCopy` rather than inserting rows one at a time.

**Q86. Dapper vs EF?** Dapper is a lightweight micro-ORM that maps query results to .NET objects while allowing the developer to write and control SQL directly. It has very little abstraction overhead and does not provide EF-style change tracking. EF Core is a full ORM that offers LINQ queries, change tracking, relationships, migrations, and a higher-level unit-of-work experience, but generated SQL must still be inspected for performance-sensitive paths. I choose based on the use case; a team may use EF Core for common CRUD and Dapper for complex or performance-sensitive read queries, provided both approaches are maintained consistently.

**Q87. Calling a stored procedure from EF Core?** For a query that returns entity-shaped results, I can use `FromSql` or `FromSqlInterpolated` with parameterized input. For non-query commands, I can use `ExecuteSql` or `ExecuteSqlInterpolated` in supported EF Core versions. I make sure values are passed as parameters rather than concatenated into SQL text, and I check whether the result maps to an entity type or a DTO/keyless entity. The exact API differs by EF Core version, so I would use the method supported by the project's version.

## Part 10: Scenario Questions (answer with real stories)

1. **A report query takes 5 minutes. Walk me through your approach.** I would first confirm the exact query, parameters, expected result, and whether the slowdown is consistent or limited to certain executions. I would capture the actual execution plan and measure logical reads, CPU time, and elapsed time using tools such as `SET STATISTICS IO, TIME ON` and Query Store. Then I would inspect row-estimate differences, scans, lookups, expensive joins, spills, implicit conversions, and blocking. Based on the evidence, I might rewrite a non-SARGable predicate, update statistics, or add or adjust an index. Finally, I would compare the before-and-after results using the same representative parameters and confirm that the change has not harmed other workloads.
2. **Users report random timeouts.** I would establish whether the timeouts affect one endpoint, one database, or the whole application, and correlate them with timestamps, deployments, traffic, and parameter values. On SQL Server, I would inspect active requests, blocking chains, long-running transactions, deadlock graphs, wait statistics, CPU, I/O, `tempdb`, and transaction-log pressure. On the .NET side, I would check command timeouts, connection-pool usage, connections that are not being disposed, and whether the application is issuing too many queries. I would identify the bottleneck before increasing timeout values, because a larger timeout can hide the symptom without fixing the cause.
3. **How would you delete 50 million rows from a live table?** I would not issue one huge delete without first checking the business window, foreign keys, triggers, indexes, transaction-log capacity, replication/availability-group impact, and downstream dependencies. If the rows can be removed in batches, I would delete a controlled number at a time using an index that supports the filter, commit each batch, monitor log usage and blocking, and throttle or pause if the production workload is affected. For a date-partitioned table, partition switching may be a better option because it can move an entire old partition efficiently when the schema and constraints meet the requirements. I would validate row counts and recovery requirements before and after the operation.

```sql
WHILE 1 = 1
BEGIN
    DELETE TOP (10000) FROM AuditLog WHERE CreatedAt < '20240101';
    IF @@ROWCOUNT = 0 BREAK;
END
```

4. **A stored procedure is fast in SSMS but slow from the app.** I would compare the exact SQL call, parameter values and data types, SET options, database context, and execution plans used by SSMS and the application. One possible cause is parameter sniffing, where a cached plan compiled for one parameter distribution performs poorly for another. An implicit conversion caused by a parameter type or size mismatch can also affect index usage. I would use Query Store and actual plan details to confirm the cause, then test a targeted fix such as correcting parameter metadata, improving an index, recompiling a statement, or handling skewed parameter cases separately. I would not assume `ARITHABORT` or parameter sniffing is the cause without evidence.
5. **Design a schema for orders and inventory.** I would identify the main entities and relationships first: customers, orders, order lines, products, warehouses, and inventory balances or movements. I would use primary and foreign keys, appropriate unique and check constraints, and a normalized transactional design to avoid duplicated facts. I would decide whether inventory is represented as a current balance, an immutable movement ledger, or both, based on audit and concurrency requirements. I would add indexes for the actual order lookup, reporting, and stock-check queries, and consider transaction boundaries to prevent two requests from selling the same available stock. I would also discuss history, archiving, and how the design supports future growth.
6. **How do you safely deploy a schema change on a large table?** I would use an expand-and-contract approach so the application and database remain compatible during deployment. For example, I might first add a nullable column, deploy application code that can read both old and new formats, and backfill existing rows in small batches while monitoring locks, log growth, and replication lag. After validating the data, I would make the new column mandatory or remove the old column in a later release. I would review whether the required index operation is online in the target SQL Server edition/version, prepare a rollback or forward-fix plan, and test the migration against production-like data volume.

## Part 11: Rapid-Fire Revision

- Clustered index: one per table. Non-clustered: up to 999.
- COUNT(\*) counts all rows; COUNT(col) skips NULLs.
- NOT IN fails with NULLs; use NOT EXISTS.
- Functions on columns in WHERE break index seeks.
- Temp tables have statistics; table variables traditionally do not.
- RCSI can reduce reader/writer blocking; it does not eliminate writer/writer blocking or every blocking cause.
- Deadlock victim error: 1205. Retry in the app.
- Use THROW, `SET XACT_ABORT ON`, and `SCOPE_IDENTITY()`.
- Do not rebuild/reorganize based on a universal fragmentation threshold; evaluate page count, density, workload, and measured impact.
- Parameter sniffing fixes: RECOMPILE, OPTIMIZE FOR, Query Store forcing.
- Plan to read: estimated vs actual rows, lookups, spills, implicit conversions.
- Your own stories: one slow query, one deadlock, one design decision, each with measurable results.

## Study Plan Pointer (28 hours)

Performance (Part 4) 9h, queries (Part 5) 6h, transactions and programming objects (Parts 6 and 7) 5h, design and advanced (Part 8) 4h, mock Q&A including .NET and scenarios (Parts 9 and 10) 4h. Keep the last 2 to 3 days for the rapid-fire list and mocks only.

# Interview Mode: Senior-Level Depth (6+ Years)

Everything below is about how you perform in the room: how to structure answers, the follow-ups interviewers ask, worked examples to narrate, trap questions, and mock rounds. Use Parts 1 to 11 as the knowledge base and this section as your delivery.

## Part 12: How to Answer at Senior Level

Use a four-step shape for any concept question: **Definition, Why it matters, Trade-off, Example from your work.** Keep the first pass to 30 to 45 seconds, then let them drill in.

- **Junior answer:** "A clustered index sorts the data."
- **Senior answer:** "A clustered index is the table stored in key order, so there is only one. I choose a narrow, static, ever-increasing key because every non-clustered index carries it. On one project we had a GUID clustered key and saw heavy page splits, so we moved to an INT identity with the GUID as a unique non-clustered key and cut insert time and fragmentation."

**Habits that signal seniority**

- Say "it depends" and then name what it depends on.
- Mention trade-offs (read vs write cost, storage vs speed).
- Quote numbers: rows, durations before and after, percent improvement.
- Say how you verified (actual plan, STATISTICS IO, Query Store).
- Admit what you would test first rather than guessing.

## Part 13: Worked Examples to Narrate

### 13.1 Parameter sniffing, end to end

**Setup:** `Orders` has 10 million rows. Customer 1 has 2 million orders; customer 2 has 3.

```sql
CREATE PROCEDURE dbo.GetOrdersByCustomer @CustomerId int AS
SELECT OrderId, OrderDate, Amount FROM Orders WHERE CustomerId = @CustomerId;
```

**What happens:**

1. The first call is for customer 2 (3 rows). The optimizer may choose an Index Seek plus Key Lookups for the small customer and cache that plan; whether this is actually chosen depends on indexes, statistics, and cost estimates.
2. The next call is for customer 1 (2 million rows). The cached plan does 2 million key lookups, which takes minutes and hammers I/O.
3. In SSMS (different SET options, fresh compile) it looks fast, so it is "slow only from the app."

**How to prove it:** compare estimated vs actual rows in the actual plan (estimate 3, actual 2,000,000), check `ParameterCompiledValue` vs `ParameterRuntimeValue` in the plan XML, or see two plans for one query in Query Store.

**Fixes, in order of preference:**

- Test a covering index such as `INCLUDE (OrderDate, Amount)`, but do not assume it is optimal for both highly selective and highly non-selective parameter values; compare plans, reads, writes, and storage.
- `OPTION (RECOMPILE)` on this statement if it is not called thousands of times per second.
- `OPTIMIZE FOR UNKNOWN` for an averaged plan.
- Branch the logic (big customers vs small) into separate statements or procedures.
- Query Store plan forcing as a stopgap.

**Say this:** "I would not reach for RECOMPILE first on a hot path, because compile CPU adds up. I would first check indexing, then choose between recompile and plan forcing based on call frequency."

### 13.2 Deadlock, end to end

```sql
-- Session 1
BEGIN TRAN;
UPDATE Accounts SET Balance = Balance - 10 WHERE Id = 1;
WAITFOR DELAY '00:00:05';
UPDATE Accounts SET Balance = Balance + 10 WHERE Id = 2;

-- Session 2 (run at the same time)
BEGIN TRAN;
UPDATE Accounts SET Balance = Balance - 10 WHERE Id = 2;
WAITFOR DELAY '00:00:05';
UPDATE Accounts SET Balance = Balance + 10 WHERE Id = 1;
```

Session 1 holds a lock on row 1 and wants row 2; session 2 holds row 2 and wants row 1. A cycle forms, the lock monitor detects it (about every 5 seconds, faster under contention), and one session is killed with error 1205.

**Get the deadlock graph:**

```sql
WITH x AS (
  SELECT CAST(st.target_data AS xml) AS td
  FROM sys.dm_xe_session_targets st
  JOIN sys.dm_xe_sessions s ON s.address = st.event_session_address
  WHERE s.name = 'system_health' AND st.target_name = 'ring_buffer'
)
SELECT n.query('.') AS DeadlockGraph
FROM x CROSS APPLY td.nodes('RingBufferTarget/event[@name="xml_deadlock_report"]') AS q(n);
```

**How to read the graph:** the two process nodes show the statements, the resource nodes show the locked objects and indexes, and the victim is marked. Look for the lock mode (X vs U vs S) and which index is involved.

**Fixes:**

- Fix the access order (always lower Id first).
- Shorten the transaction.
- Add an index so the UPDATE locks fewer rows (a scan locks rows it does not need).
- Enable RCSI to stop readers from deadlocking with writers.
- Retry on 1205 in the .NET layer with a short backoff.

**Common real-world variant:** a SELECT with a shared lock deadlocks with an UPDATE through a non-clustered index vs clustered index lock order mismatch. The fix is usually a covering index or RCSI.

### 13.3 Reading an execution plan out loud

A good narration: "I open the actual plan, not the estimated one. First I look at the warnings: spills to tempdb, implicit conversions, missing index hints. Then the fattest arrows and the operators with the highest cost. I compare estimated vs actual rows on each operator; a big mismatch tells me the statistics or cardinality estimate is off. I check for Key Lookups on high row counts, Scans on large tables where a Seek was possible, and Sort or Hash operators that could be avoided with a supporting index. Then I check `SET STATISTICS IO` for logical reads, because reads are the most stable measure of work."

**Quick plan red flags**

- Estimated rows 1 and actual rows 1,000,000 (bad estimate, often nested loops chosen wrongly).
- Key Lookup executed thousands of times.
- Hash Match or Sort with a spill warning.
- Table Scan on a large table with a selective predicate.
- `CONVERT_IMPLICIT` in the predicate.
- Parallelism skew or thread imbalance.

### 13.4 Slow query runbook (say it as steps)

1. Reproduce and capture the actual plan with the real parameters.
2. Run `SET STATISTICS IO, TIME ON` and note logical reads and CPU time.
3. Check statistics age: `STATS_DATE`, `sys.dm_db_stats_properties`.
4. Look for SARGability and implicit conversion problems.
5. Test an index change in a lower environment; compare reads before and after.
6. Check whether the problem is the query or the environment (blocking, memory, tempdb, I/O).
7. Document, deploy, and monitor with Query Store.

### 13.5 Blocking runbook

```sql
-- Who is blocking whom (head blocker first)
SELECT r.session_id, r.blocking_session_id, r.wait_type, r.wait_time,
       s.login_name, s.host_name, DB_NAME(r.database_id) AS db,
       t.text AS sql_text
FROM sys.dm_exec_requests r
JOIN sys.dm_exec_sessions s ON s.session_id = r.session_id
CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) t
WHERE r.blocking_session_id <> 0;

-- Open transactions that never finished
SELECT s.session_id, s.login_name, s.status, at.transaction_begin_time
FROM sys.dm_tran_active_transactions at
JOIN sys.dm_tran_session_transactions st ON st.transaction_id = at.transaction_id
JOIN sys.dm_exec_sessions s ON s.session_id = st.session_id;
```

**What to say:** "I find the head blocker, not just the victims. If it is a sleeping session with an open transaction, it is usually an application bug (no commit, transaction held during a remote call). I would fix the code first and use RCSI to reduce reader/writer blocking; I would only kill a session as a last resort."

## Part 14: Follow-Up Ladders (what interviewers ask next)

### Indexes

1. *You added an index but the query still scans. Why?* Predicate not SARGable, low selectivity (optimizer prefers a scan), stale statistics, implicit conversion, leading column mismatch, or the index does not cover and lookups cost more than a scan.
2. *How many indexes are too many?* Depends on the write rate. For write-heavy OLTP keep a handful of well-chosen ones per table and drop unused ones using `sys.dm_db_index_usage_stats`; for read-heavy reporting more are acceptable.
3. *Should you index every foreign key?* Usually yes. It speeds joins and avoids scans/locking on parent deletes or updates.
4. *Does an index help `ORDER BY`?* Yes, if the index order matches, it avoids a Sort operator.
5. *Why did the optimizer ignore my missing index suggestion?* Suggestions come from a single query's plan and often overlap existing indexes; merge them thoughtfully rather than creating each one.
6. *What is index selectivity?* Distinct values divided by total rows. High selectivity indexes seek well; low selectivity (a bit column) rarely helps unless filtered.

### Transactions and locking

1. *What happens if a client disconnects mid-transaction?* The session ends and SQL Server rolls back uncommitted work (a long rollback can take as long as the original work).
2. *Why not use SERIALIZABLE everywhere?* Range locks cause heavy blocking and deadlocks; use only where phantoms are truly unacceptable.
3. *What does RCSI cost?* Version store in tempdb, 14 extra bytes per row, and some update overhead; monitor tempdb size and long-running transactions.
4. *Two users update the same row. How do you avoid lost updates?* Optimistic concurrency with `rowversion`, or pessimistic locking with `UPDLOCK` in a short transaction.
5. *Implicit vs explicit transactions?* Every single statement is atomic by itself (autocommit); explicit `BEGIN TRAN` groups statements.

### Performance

1. *CPU is at 100%. What do you check?* Top CPU queries (`sys.dm_exec_query_stats`, Query Store), compilation storms (plan cache bloat, no parameterization), missing indexes causing scans, scalar UDFs, and parallelism settings (MAXDOP, cost threshold).
2. *What does MAXDOP and cost threshold for parallelism do?* MAXDOP caps threads per query; cost threshold sets the plan cost above which parallel plans are considered (the default of 5 is too low for most servers, commonly raised to 25 to 50).
3. *What is plan cache bloat?* Many single-use ad hoc plans; mitigate with parameterization, `optimize for ad hoc workloads`, and forced parameterization where appropriate.
4. *How do you find unused indexes safely?* Use usage stats over a full business cycle (stats reset on restart), disable before dropping, and keep a script to recreate.
5. *How do you reduce tempdb spills?* Fix cardinality estimates (statistics, indexes), reduce row width, and ensure enough memory grant.

### Design

1. *Soft delete vs hard delete?* Soft delete keeps history but needs filtered indexes and consistent query filters (EF global query filters); hard delete plus archiving keeps tables lean.
2. *How do you model many-to-many?* A junction table with a composite primary key and foreign keys to both sides.
3. *Surrogate vs natural key?* Surrogate keys (INT/BIGINT identity) are narrow and stable; keep a unique constraint on the natural key.
4. *How do you store hierarchies?* Adjacency list with recursive CTE, `hierarchyid`, or materialized path; adjacency list is the simplest and usually sufficient.
5. *How do you handle auditing?* Temporal tables, triggers writing to audit tables, CDC, or application-level audit; choose by volume and who must see it.

### .NET and SQL together

1. *Why does EF sometimes generate slow SQL?* Client-side evaluation, large `Include` graphs causing cartesian explosion, `Contains` with large lists, and lazy loading N+1.
2. *How do you handle transient SQL errors?* Enable `EnableRetryOnFailure` (EF Core) or Polly, and make operations idempotent.
3. *How do you manage transactions across multiple repositories?* Share one `DbContext` or use `TransactionScope`/`IDbContextTransaction`; avoid distributed transactions where possible.
4. *Connection pool exhausted: why?* Connections not disposed, long-running queries holding connections, or pool size too small for load.

## Part 15: Trap Questions and Common Mistakes

- **"Does a primary key have to be clustered?"** No. It is clustered by default, but you can choose a non-clustered PK and cluster elsewhere.
- **"Is `SELECT COUNT(*)` slower than `COUNT(1)`?"** No, they are equivalent.
- **"Does an index on a column always get used?"** No; selectivity, SARGability and coverage decide.
- **"Does TRUNCATE skip the log?"** No; it logs page deallocations, so it is minimally logged, not unlogged, and can be rolled back.
- **"Does NOLOCK make queries faster safely?"** No; it risks dirty, missing or duplicate rows.
- **"Does `WITH (NOLOCK)` avoid taking locks entirely?"** It still takes schema stability locks.
- **"Is a CTE faster than a subquery?"** Not inherently; it is not materialized and is re-evaluated per reference.
- **"Does a table variable live only in memory?"** No; it is in tempdb like a temp table.
- **"Does `ORDER BY` in a view guarantee order?"** No; order is only guaranteed by an `ORDER BY` on the outermost query.
- **"Is `@@IDENTITY` safe?"** No, triggers can change it; use `SCOPE_IDENTITY()` or `OUTPUT`.
- **"Does a foreign key create an index?"** No, it does not; you create it yourself on the child column.
- **"Is deleting rows enough to shrink the file?"** No; free space stays in the file. Avoid routine `DBCC SHRINKFILE` because it fragments indexes.
- **"Is `SELECT *` bad only for style?"** No; it prevents covering indexes, increases I/O and network, and breaks when columns change.
- **"Is OR always slow?"** Not always, but `OR` across different columns can force scans; consider `UNION ALL` of two seeks.

## Part 16: Your Story Bank (fill with your real examples)

Prepare 5 stories using **Situation, Task, Action, Result**, with numbers. Template:

> **Situation:** The nightly order report ran 45 minutes and began failing during peak load. **Task:** Get it under 5 minutes without changing the output. **Action:** Captured the actual plan, found a key lookup on 3 million rows and a scalar UDF in the SELECT. Added a covering index, replaced the UDF with an inline TVF, and updated statistics. **Result:** Runtime dropped from 45 minutes to 3 minutes; logical reads fell by 95%; no more timeouts.

**Stories to prepare**

1. A slow query or procedure you tuned (before/after numbers).
2. A deadlock or blocking incident you diagnosed and fixed.
3. A schema or index design decision and its trade-off.
4. A production incident (log full, tempdb, runaway query) and how you handled it.
5. A data migration or large batch operation you ran safely.
6. (Bonus) A time you disagreed on an approach, such as NOLOCK vs RCSI, and how you resolved it.

My notes for your stories (edit here):

- Story 1:
- Story 2:
- Story 3:
- Story 4:
- Story 5:

## Part 17: 15 Questions to Answer in 30 Seconds

Practice these out loud with a timer. Aim for a clear definition plus one trade-off.

1. Clustered vs non-clustered index.
2. What is a covering index?
3. Seek vs scan, and is a scan always bad?
4. What is parameter sniffing and how do you fix it?
5. Blocking vs deadlock.
6. What does RCSI do and what does it cost?
7. Temp table vs table variable.
8. Stored procedure vs function.
9. DELETE vs TRUNCATE.
10. What is SARGability, with an example?
11. RANK vs DENSE\_RANK vs ROW\_NUMBER.
12. UNION vs UNION ALL.
13. Why avoid cursors?
14. What is fragmentation and when do you rebuild vs reorganize?
15. Normalization vs denormalization: when each?

## Part 18: Mock Interview Round (60 minutes)

Use this to simulate the real thing, with a friend or with me quizzing you.

| Time | Block | What to do |
| --- | --- | --- |
| 0 to 10 min | Warm-up | 5 rapid-fire fundamentals from Part 17 |
| 10 to 30 min | Performance deep dive | One scenario (slow query, CPU, timeouts) plus 3 follow-ups from Part 14 |
| 30 to 45 min | Live queries | Two problems: top N per group and duplicate removal, written without help |
| 45 to 55 min | Transactions | Deadlock or isolation scenario with follow-ups |
| 55 to 60 min | Story | One STAR story from Part 16, no notes |

**Self-scoring checklist (after each mock)**

- Did I give a clear definition in the first 30 seconds?
- Did I mention a trade-off?
- Did I give a number or a concrete example?
- Did I say how I would verify the fix?
- Did I ramble past 2 minutes without being asked?
- Which two questions did I hesitate on? (Write them down and revise them.)

**Live-query warm-ups (write each in under 5 minutes)**

1. Third highest salary per department.
2. Customers whose total spend is above the average customer spend.
3. Orders placed in the 7 days after a customer's first order.
4. Remove duplicate rows from a table with no primary key.
5. Islands of consecutive dates a user was active.
6. Show each employee with their manager's name and the level in the hierarchy.

## Part 19: Final Checklist Before the Interview

- Revise Part 17 answers out loud once more.
- Re-read the deadlock, sniffing and blocking walkthroughs (Part 13).
- Have your 5 stories memorized as bullet points with numbers.
- Test queries in a real SQL Server instance, not just on paper; typing them from memory matters.
- Prepare 3 questions to ask them: data volume and growth, how they handle monitoring and incidents, and how they review schema changes.
- Sleep well; no new topics the night before.


---

# Part 20: Senior SQL Server Topics to Close the Remaining Gaps

This section adds the areas commonly probed in interviews for experienced .NET backend engineers. Learn the concepts, then practice the SQL and explain the trade-offs. Exact behavior can vary by SQL Server version, compatibility level, edition, and database settings.

## 20.1 Constraints and data integrity

**Q88. What is the difference between PRIMARY KEY, UNIQUE, FOREIGN KEY, CHECK, and DEFAULT?** A primary key uniquely identifies each row and does not allow `NULL`. A unique constraint enforces uniqueness on a column or set of columns but is not necessarily the table's primary identifier. A foreign key enforces referential integrity by requiring a child value to match a referenced parent key, subject to `NULL` rules. A check constraint validates a Boolean condition for inserted or updated values, such as ensuring an amount is non-negative. A default constraint supplies a value when an insert omits that column; it does not prevent an explicitly supplied invalid value unless another constraint does so.

- `PRIMARY KEY`: uniquely identifies each row; one per table; key columns cannot be `NULL`.
- `UNIQUE`: enforces uniqueness on a column or column combination. SQL Server implements it with a unique index; `NULL` behavior should be tested/understood for the key definition.
- `FOREIGN KEY`: enforces referential integrity between child and parent keys. SQL Server does not automatically create an index on the child foreign-key columns.
- `CHECK`: enforces a Boolean rule for inserted/updated values.
- `DEFAULT`: supplies a value when an insert omits the column or uses `DEFAULT`; it does not replace `NOT NULL`.

```sql
CREATE TABLE dbo.Product
(
    ProductId   int IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_Product PRIMARY KEY,
    SKU         varchar(40) NOT NULL
        CONSTRAINT UQ_Product_SKU UNIQUE,
    Price       decimal(12,2) NOT NULL
        CONSTRAINT CK_Product_Price CHECK (Price >= 0),
    IsActive    bit NOT NULL
        CONSTRAINT DF_Product_IsActive DEFAULT (1)
);

CREATE TABLE dbo.OrderItem
(
    OrderItemId int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ProductId   int NOT NULL,
    Quantity    int NOT NULL CHECK (Quantity > 0),
    CONSTRAINT FK_OrderItem_Product
        FOREIGN KEY (ProductId) REFERENCES dbo.Product(ProductId)
);

CREATE INDEX IX_OrderItem_ProductId ON dbo.OrderItem(ProductId);
```

**Senior point:** Put durable data rules in the database as well as validating at the API boundary. Application validation improves user experience; constraints protect data from every writer.

## 20.2 SQL Server execution and storage internals

**Q89. Explain what happens when SQL Server executes a query.** SQL Server first parses the submitted statement to check its syntax and builds an internal representation. It then performs binding and name resolution, and the optimizer considers possible execution strategies using statistics, indexes, constraints, and estimated costs. The chosen execution plan is compiled or reused from cache, and the execution engine runs the operators to retrieve or modify data. For data changes, SQL Server records the required log information and follows write-ahead logging rules. In an interview, I would emphasize that the optimizer chooses a physical plan; the written order of SQL clauses is not necessarily the order in which operators execute.

1. The client sends a batch or RPC request.
2. SQL Server parses and binds names/types, then optimizes the statement.
3. The optimizer estimates cardinalities and compares candidate physical plans using statistics, metadata, and cost models.
4. The execution engine runs the chosen plan.
5. Pages are read from the buffer pool if present, or fetched from storage if not.
6. Results are returned to the client; writes generate log records and modify data pages.

**Q90. What is the buffer pool?** The buffer pool is the part of SQL Server memory used to cache database pages so the engine does not need to read the same pages from storage repeatedly. When a query needs a page already in memory, SQL Server performs a logical read; when the page must be fetched from storage, it performs a physical read into memory. A query can still be expensive even when it performs no physical reads, because a large number of logical reads consumes CPU and memory bandwidth. I use logical reads alongside CPU and elapsed time when comparing query performance.

**Q91. Explain the transaction log and write-ahead logging.** SQL Server writes log records that describe transaction changes to the transaction log. Write-ahead logging means the relevant log records must be hardened to stable storage before the corresponding dirty data pages are written to the data files. This allows SQL Server to redo committed work and undo incomplete work during crash recovery. A transaction's commit normally waits for its log records to be flushed, which is a key part of durability; delayed durability can change that behavior when explicitly configured.

**Q92. Checkpoint vs lazy writer vs log writer?** A checkpoint writes dirty data pages from the buffer pool to the data files and records enough information in the log to help reduce the amount of work needed during crash recovery. The lazy writer frees buffer-pool space by finding pages that can be removed from memory when memory pressure requires it; it is not simply a process that writes every dirty page. The log writer flushes transaction log records to stable storage, especially when transactions commit. These processes have different responsibilities: checkpoint and lazy writer deal with data-page cache management, while log writer handles transaction-log durability.

- Checkpoint writes dirty data pages to reduce recovery work; it does not mean the transaction log can always be truncated.
- Lazy writer manages buffer-pool pressure by freeing buffers when needed.
- Log writer flushes log records to stable storage.

**Q93. Why can the transaction log keep growing?** The log can grow when SQL Server cannot mark older log records as reusable. Common causes include not taking log backups in the FULL recovery model, a long-running transaction, replication or availability-group lag, and large operations that generate substantial log activity. I check `sys.databases.log_reuse_wait_desc`, log-space usage, active transactions, and backup history to identify the actual blocker. I do not repeatedly shrink the log as a routine solution; I remove the cause and configure a sensible log size and backup schedule.

## 20.3 Cardinality estimates, memory grants, and parallelism

**Q94. What is cardinality estimation?** Cardinality estimation is the optimizer's process of predicting how many rows each operation in a query will return. SQL Server uses those estimates to choose join order, join algorithms, access methods, memory grants, and whether parallelism is worthwhile. If estimates are far from the actual row counts, the optimizer may choose a plan that performs poorly, such as using nested loops for a very large input. I compare estimated and actual rows in the execution plan and investigate statistics, predicates, parameter values, and data correlation when there is a large mismatch.

**Q95. What is a memory grant?** A memory grant is the amount of workspace memory SQL Server reserves for a query's operators, particularly sorts and hash operations. If the grant is too small, an operator may spill intermediate data to `tempdb`, increasing I/O and query duration. If the grant is much larger than needed, it can reduce concurrency because memory is reserved for a query that does not use it. I inspect the actual execution plan's memory-grant information and related runtime metrics, then address the underlying estimates or query shape rather than simply increasing server memory.

**Q96. What is a spill?** A spill occurs when an operator such as Sort or Hash Match cannot complete its work using the memory grant it received and has to write intermediate data to `tempdb`. Spills can increase I/O and make a query slower, especially when they involve large data sets. I investigate whether the row estimates were inaccurate, whether rows are wider than necessary, whether statistics or indexes need attention, and whether concurrent workload is affecting memory availability. Increasing memory is not automatically the right answer because the root cause may be a poor query or incorrect estimates.

**Q97. Is parallelism bad?** No. Parallelism allows SQL Server to divide parts of a query across multiple worker threads, which can improve performance for large scans, joins, and aggregations. However, parallel execution adds coordination and worker-thread costs, and it can increase memory or CPU pressure when too many queries run concurrently. I inspect the plan and wait statistics before changing `MAXDOP` or cost threshold for parallelism. Those settings should be based on the server workload and tested carefully rather than changed to eliminate every parallel operator.

## 20.4 Stored procedures and dynamic SQL

**Q98. How do you write a safe, reusable stored procedure?**

```sql
CREATE OR ALTER PROCEDURE dbo.GetOrders
    @CustomerId int,
    @FromDate   date,
    @ToDate     date
AS
BEGIN
    SET NOCOUNT ON;

    SELECT OrderId, CustomerId, OrderDate, Amount
    FROM dbo.Orders
    WHERE CustomerId = @CustomerId
      AND OrderDate >= @FromDate
      AND OrderDate < DATEADD(DAY, 1, @ToDate)
    ORDER BY OrderDate, OrderId;
END;
```

Use explicit parameter types, schema-qualified object names, `SET NOCOUNT ON`, predictable result sets, and appropriate error handling. Avoid concatenating user input into SQL.

**Q99. How do you return values from a stored procedure?** A stored procedure can return rows through one or more result sets, return a scalar value through an `OUTPUT` parameter, or return an integer status code using the `RETURN` statement. I use a result set when the caller needs a collection of records, an output parameter for a specific scalar value, and a return code for success or status conventions. I do not confuse the integer return status with the data returned by a `SELECT` statement; they are separate mechanisms and are consumed differently by ADO.NET or Dapper.

```sql
CREATE OR ALTER PROCEDURE dbo.GetOrderCount
    @CustomerId int,
    @OrderCount int OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @OrderCount = COUNT(*)
    FROM dbo.Orders
    WHERE CustomerId = @CustomerId;
END;
```

**Q100. How do you parameterize dynamic SQL?** I use `sys.sp_executesql` and define typed parameters for values such as IDs, dates, and search terms. This prevents values from being treated as executable SQL text and can also support plan reuse. Table names, column names, and sort directions cannot be passed as ordinary SQL parameters, so I validate those identifiers against a strict allow-list and use `QUOTENAME` where appropriate. I never concatenate raw user input into a dynamic SQL statement.

## 20.5 APPLY, recursive CTEs, and advanced query patterns

**Q101. CROSS APPLY vs OUTER APPLY?** Both operators let the right-side table expression refer to columns from the current row on the left, which is useful for correlated subqueries and table-valued functions. `CROSS APPLY` returns only left-side rows for which the right-side expression produces at least one row. `OUTER APPLY` keeps every left-side row and returns `NULL` for the right-side columns when there is no match. I often use `OUTER APPLY` to retrieve the latest related record while still keeping parent rows that have no related record.

**Q102. When would you use a recursive CTE?** I use a recursive CTE when data has a parent-child hierarchy, such as employees and managers, product categories, or bill-of-materials structures. The CTE has an anchor query that selects the starting rows and a recursive member that finds the next level. I include a suitable `MAXRECURSION` limit to protect against unexpectedly deep recursion, and I also consider how to detect or prevent cycles in the underlying data. A recursion limit is a safety mechanism; it does not by itself guarantee that the hierarchy is valid.

**Q103. How do you find consecutive dates?** One approach is to use `LAG()` to compare each date with the previous date and identify where a gap occurs. I can then use a running sum over those break indicators to assign a group number to each consecutive-date island. Before doing this, I make sure the data is at the correct grain, such as one distinct row per user per calendar date, because duplicate dates can affect the grouping. I would clarify whether consecutive means calendar days, business days, or consecutive months before writing the final query.

```sql
WITH DistinctActivity AS
(
    SELECT DISTINCT UserId, CAST(ActivityAt AS date) AS ActivityDate
    FROM dbo.UserActivity
),
Breaks AS
(
    SELECT UserId, ActivityDate,
           CASE
             WHEN LAG(ActivityDate) OVER
                  (PARTITION BY UserId ORDER BY ActivityDate) = DATEADD(DAY, -1, ActivityDate)
             THEN 0 ELSE 1
           END AS IsNewIsland
    FROM DistinctActivity
),
Islands AS
(
    SELECT UserId, ActivityDate,
           SUM(IsNewIsland) OVER
             (PARTITION BY UserId ORDER BY ActivityDate ROWS UNBOUNDED PRECEDING) AS IslandId
    FROM Breaks
)
SELECT UserId, MIN(ActivityDate) AS StartDate, MAX(ActivityDate) AS EndDate,
       COUNT(*) AS ConsecutiveDays
FROM Islands
GROUP BY UserId, IslandId;
```

## 20.6 Index design beyond the basics

**Q104. What is a filtered index and when is it useful?** A filtered index stores only the rows that satisfy a defined predicate, for example rows where `IsActive = 1` or where a processed date is `NULL`. It can be smaller and cheaper to maintain than a full-table index, and it can improve queries that repeatedly access that subset. The query predicate must be compatible with the filter, and parameterization can influence whether the optimizer can safely use the filtered index. I use it when the subset is meaningful and the workload frequently queries it.

**Q105. What is a composite index's left-prefix behavior?** A composite index is ordered by its first key column, then its second key column, and so on. Therefore, an index on `(A, B, C)` naturally supports searches using `A`, `(A, B)`, or `(A, B, C)`, but it is not generally a direct seek structure for a predicate on `B` alone. When designing the key order, I consider the application's actual filters, joins, sort requirements, and equality/range predicates. I do not follow a rigid rule such as always putting the most selective column first without looking at the workload.

**Q106. What is a heap forwarded record?** In a heap, if an update increases a row's size and the row no longer fits on its original page, SQL Server may move the row to another page and leave a forwarding pointer at the original location. A query that reaches the row through that original location must follow the pointer, which can add extra I/O. I can monitor forwarded fetches and investigate whether the heap's update pattern is causing a performance issue. A clustered index may be appropriate, but I would make that decision based on the workload rather than treating every heap as a problem.

## 20.7 Production maintenance, backup, and recovery

**Q107. What is the difference between a backup and high availability?** A backup is a recoverable copy of data that helps restore the database after accidental deletion, corruption, or a disaster. High availability is designed to keep the service running or reduce downtime when a server or component fails. A replica can help with availability, but it is not a substitute for backups because accidental deletes or corrupt changes may also be replicated. A production design normally needs both a tested backup-and-restore strategy and an appropriate HA/DR design.

**Q108. Explain RPO and RTO.** RPO, or Recovery Point Objective, defines how much data loss the business can tolerate, usually expressed as a time window. RTO, or Recovery Time Objective, defines how long the service can remain unavailable before it must be restored. These targets influence backup frequency, transaction-log backup cadence, replication or availability-group design, and the recovery process. I would also validate the targets by performing restore and failover tests rather than relying only on the documented plan.

**Q109. How do you prove backups are usable?** A successful backup job only proves that SQL Server created a backup file; it does not prove that the organization can restore the database within its recovery targets. I regularly perform test restores in an isolated environment, validate the full/differential/log backup chain, run integrity checks where appropriate, and measure the time required to recover. I document the restore steps and verify application connectivity after the restore. Restore testing is the practical evidence that the backup strategy works.

**Q110. What is Query Store's role in production?** Query Store maintains query text, execution-plan history, and runtime statistics over time, depending on its configuration and retention policy. It is useful when a query regresses after a deployment, when a plan changes, or when I need to identify queries consuming the most CPU, duration, or reads. Query Store can force a known plan as a mitigation, but I still investigate why the new plan is slower and whether the forced plan remains suitable as data changes.

## 20.8 .NET application integration: interview-ready depth

**Q111. Why explicitly set SQL parameter types and sizes?** Explicitly setting parameter types and sizes helps SQL Server compare parameters with columns using compatible metadata. This can avoid unnecessary implicit conversions, improve plan consistency, and prevent parameters from being sent with unnecessarily large or incorrect lengths. In ADO.NET, I specify `SqlDbType`, size, precision, and scale when they matter. This is particularly important for high-volume queries where a parameter metadata mismatch can affect index usage or plan reuse.

```csharp
command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;

var amount = command.Parameters.Add("@Amount", SqlDbType.Decimal);
amount.Precision = 12;
amount.Scale = 2;
amount.Value = total;
```

**Q112. How do you prevent SQL injection with Dapper?** In Dapper, I pass user-supplied values as parameters using anonymous objects or `DynamicParameters`, rather than concatenating them into the SQL string. Dapper sends those values separately from the SQL command text, so the database treats them as data. Parameters cannot represent identifiers such as table names, column names, or sort directions, so I validate those against a fixed allow-list and only then construct that part of the query. Parameterization is the default approach for every value coming from a user or external source.

```csharp
var rows = await connection.QueryAsync<Order>(
    "SELECT OrderId, Amount FROM dbo.Orders WHERE CustomerId = @CustomerId",
    new { CustomerId = customerId });
```

**Q113. How do you handle transient errors and retries?** I retry only errors that are known to be transient, such as certain temporary connectivity or failover conditions, rather than retrying every SQL exception. Retries should be bounded and use exponential backoff with jitter so many application instances do not retry at the same moment. The operation must also be safe to repeat, which may require idempotency keys or checking whether a previous attempt committed. In EF Core I can configure a provider execution strategy such as `EnableRetryOnFailure`; for other data-access code I can use a controlled resilience policy. I avoid stacking retries at multiple layers because that can multiply delays and database load.

**Q114. What is the difference between connection pooling and keeping one connection open?** ADO.NET connection pooling reuses physical database connections behind logical `SqlConnection` objects. The application should open a connection shortly before it needs it and dispose it promptly; disposal normally returns the physical connection to the pool instead of closing the network connection. This avoids the overhead of establishing a new physical connection for every operation. I do not keep one shared `SqlConnection` open for the lifetime of the application or share it concurrently across requests; I let the pool manage reuse and monitor for leaks or long-running commands.

**Q115. What is the N+1 query problem?** The N+1 problem happens when an application first runs one query to retrieve a set of parent records and then runs one additional query for each parent to retrieve related data. For example, fetching 50 orders and then querying the customer separately for each order can generate 51 database round trips. I detect it through EF Core logging, SQL tracing, or request-level database metrics. I then use a projection, join, eager loading, or batched query to fetch the required data efficiently, while avoiding an unnecessarily large object graph.

**Q116. How do you manage a transaction in EF Core?** When the database provider supports transactions, EF Core wraps a single `SaveChanges()` call in a transaction by default, so all changes in that call succeed or fail together. If I need multiple operations or multiple `SaveChanges()` calls to be atomic, I can create an explicit transaction using `BeginTransaction` or `Database.BeginTransactionAsync`. I keep the transaction short and avoid external network calls while it is open. If I use a retrying execution strategy, I also follow EF Core's guidance for executing the complete transaction as a retriable unit.

## Part 20.9 Interview drills: answer, then defend the trade-off

For each prompt, answer in 60–90 seconds, then explain how you would validate the answer in a real system.

1. A query is fast for one customer and slow for another. How do you prove or disprove parameter sniffing?
2. An index seek became a scan after a deployment. What changed could cause that?
3. CPU is high but disk latency is normal. What evidence do you collect?
4. The transaction log is full. What do you check before taking action?
5. A request times out in the API but the SQL query is fast in isolation. What else could be responsible?
6. Two APIs update the same inventory row concurrently. How do you prevent overselling?
7. A migration adds a non-null column to a very large table. How do you deploy it safely?
8. A report needs the latest row per customer. Compare `ROW_NUMBER`, `APPLY`, and an aggregate/join approach.
9. A query returns duplicates after adding a join. How do you identify the cardinality issue?
10. An EF Core endpoint executes hundreds of SQL statements. How do you investigate and fix it?

## Part 21: Correctness and Version Notes

Before memorizing any rule, qualify it with version, compatibility level, schema, and workload where appropriate.

- **Execution plans:** estimated operator cost is a model estimate, not elapsed-time truth. Use actual plans and runtime metrics.
- **Fragmentation:** no universal percentage threshold justifies maintenance on every index.
- **Statistics:** auto-update thresholds vary; inspect modification counters and estimate quality.
- **Table variables:** SQL Server 2019+ deferred compilation can improve initial row estimates under the relevant compatibility level, but table variables still do not have the same statistics behavior as temp tables.
- **Lock escalation:** no single lock-count threshold is guaranteed in every workload.
- **Row versioning:** RCSI and SNAPSHOT have different consistency scopes; version-store location depends on database configuration.
- **EF Core concurrency:** configure `rowversion` as a concurrency token explicitly.
- **Parameter sniffing:** a covering index can help, but may not be optimal for every parameter distribution.
- **Keyset pagination:** use a deterministic, unique ordering; include a tie-breaker when the sort column is not unique.
- **String types:** `VARCHAR` can use UTF-8 collations on supported SQL Server versions; `NVARCHAR` uses UTF-16.
- **Deadlock retry:** retry error 1205 only when the operation is safe to retry; use bounded backoff and idempotency.
- **NOLOCK:** it does not mean “no locks”; schema stability locks can still be taken, and dirty/inconsistent results are possible.

## Part 22: Optional Deeper 30-Hour Preparation Plan

This plan is designed for a 6+ year .NET backend developer. It assumes you can write basic SELECT/JOIN queries and have used SQL Server in application work.

| Block | Time | What to complete | Evidence you are ready |
| --- | ---: | --- | --- |
| Fundamentals, joins, constraints | 4h | Parts 1–3 and 20.1 | Explain semantics and solve 10 queries without notes |
| Query writing | 5h | Part 5 and 20.5 | Solve ranking, duplicates, running totals, gaps/islands, hierarchy |
| Indexes and execution plans | 5h | Parts 3–4 and 20.6 | Read an actual plan and explain seek/scan/lookups |
| Performance troubleshooting | 4h | Parts 4, 13, 14 and 20.3 | Narrate a repeatable slow-query investigation |
| Transactions and concurrency | 4h | Part 6 and relevant follow-ups | Explain isolation, RCSI/SNAPSHOT, deadlocks, rowversion |
| SQL Server internals and operations | 3h | Parts 8, 20.2 and 20.7 | Explain buffer pool, log, backups, RPO/RTO |
| .NET integration and scenarios | 2h | Parts 9–10 and 20.8 | Explain Dapper/EF/ADO.NET behavior with code |
| Mock interview | 3h | Parts 14–19 and 20.9 | Complete two timed mocks and close weak areas |

### Daily practice loop (60–90 minutes)

1. **10 minutes — recall:** write what you remember before opening the notes.
2. **25 minutes — learn:** read one small topic and clarify terminology.
3. **25 minutes — execute:** run the SQL in SQL Server and inspect results.
4. **10 minutes — explain:** answer aloud as if speaking to an interviewer.
5. **5 minutes — log gaps:** record what you could not explain and revisit it.

### Readiness scorecard

Score each area from 0 to 2: `0 = cannot explain`, `1 = can explain with notes`, `2 = can explain and demonstrate without notes`.

| Area | Score (0–2) |
| --- | ---: |
| Query fundamentals and joins | |
| Window functions and query writing | |
| Index design | |
| Actual execution plans and tuning | |
| Statistics and cardinality estimation | |
| Transactions and isolation | |
| Blocking and deadlocks | |
| SQL Server internals and transaction log | |
| Stored procedures and dynamic SQL | |
| Dapper, EF Core, and ADO.NET | |
| Production troubleshooting | |
| Real project examples and trade-offs | |

Target: **20/24 or higher**, with no zero in performance tuning, transactions, or .NET integration. This is a self-check, not a guarantee of interview success.

## Final guidance

Use this document as your main revision notebook, but do not try to memorize every sentence. For a senior .NET interview, your strongest signal is the ability to connect SQL behavior to an application symptom, gather evidence, explain trade-offs, implement a safe change, and measure the result. Never present the illustrative stories or sample metrics in this document as your own work; replace them with truthful examples from your projects.
