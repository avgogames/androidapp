package com.avgogames.codesprout.core.progress

import com.avgogames.codesprout.core.model.Block
import com.avgogames.codesprout.core.model.IdSource
import com.avgogames.codesprout.core.model.Look
import com.avgogames.codesprout.core.model.Program

/**
 * A compact text form for saved programs, e.g. `MMR P3[ML] | MM`:
 * `M` move, `L`/`R` turns, `P<n>[…]` repeat, `U[…]` repeat until flower,
 * `I<A|L|R>[…][…]` if path, `C` magic call; ` | ` separates main from the magic body.
 * Ids are reassigned on decode.
 */
object ProgramCodec {
    fun encode(program: Program): String = encodeList(program.main) + " | " + encodeList(program.magic)

    /** Returns null for text that is not a valid program, so a corrupt file never crashes the app. */
    fun decode(text: String): Program? = try {
        val parts = text.split(" | ")
        require(parts.size == 2)
        val ids = IdSource()
        Program(main = Parser(parts[0].trim(), ids).parseAll(), magic = Parser(parts[1].trim(), ids).parseAll())
    } catch (e: IllegalArgumentException) {
        null
    } catch (e: IndexOutOfBoundsException) {
        null
    }

    private fun encodeList(list: List<Block>): String = list.joinToString("") { block ->
        when (block) {
            is Block.Move -> "M"
            is Block.TurnLeft -> "L"
            is Block.TurnRight -> "R"
            is Block.CallMagic -> "C"
            is Block.Repeat -> "P${block.times}[${encodeList(block.body)}]"
            is Block.RepeatUntilGoal -> "U[${encodeList(block.body)}]"
            is Block.IfPath -> "I${block.look.name.first()}[${encodeList(block.then)}][${encodeList(block.otherwise)}]"
        }
    }

    private class Parser(private val text: String, private val ids: IdSource) {
        private var pos = 0

        fun parseAll(): List<Block> = parseList().also { require(pos == text.length) { "Trailing text" } }

        private fun parseList(): List<Block> {
            val blocks = mutableListOf<Block>()
            while (pos < text.length && text[pos] != ']') blocks += parseBlock()
            return blocks
        }

        private fun bracketed(): List<Block> {
            expect('[')
            val list = parseList()
            expect(']')
            return list
        }

        private fun expect(char: Char) {
            require(text[pos] == char) { "Expected $char at $pos" }
            pos++
        }

        private fun parseBlock(): Block {
            val char = text[pos++]
            val id = ids.next()
            return when (char) {
                'M' -> Block.Move(id)
                'L' -> Block.TurnLeft(id)
                'R' -> Block.TurnRight(id)
                'C' -> Block.CallMagic(id)
                'P' -> {
                    val times = text[pos++].digitToIntOrNull() ?: throw IllegalArgumentException("Bad repeat count")
                    Block.Repeat(id, times, bracketed())
                }
                'U' -> Block.RepeatUntilGoal(id, bracketed())
                'I' -> {
                    val look = when (text[pos++]) {
                        'A' -> Look.AHEAD
                        'L' -> Look.LEFT
                        'R' -> Look.RIGHT
                        else -> throw IllegalArgumentException("Bad look")
                    }
                    val then = bracketed()
                    Block.IfPath(id, look, then, bracketed())
                }
                else -> throw IllegalArgumentException("Unknown block '$char'")
            }
        }
    }
}
